using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;

namespace Luna.Gameplay
{
    /// <summary>Round-owned resources and six summon slots. A HUD may observe this object but never owns its lifetime.</summary>
    public sealed class LunaBattleRoster
    {
        public sealed class Slot
        {
            public GameObject Prefab
            {
                get; internal set;
            }
            public ObjectData Definition
            {
                get; internal set;
            }
            public int EntityID
            {
                get; internal set;
            }
            public bool IsPending
            {
                get; internal set;
            }
            public float Cooldown
            {
                get; internal set;
            }
            public float Remaining
            {
                get; internal set;
            }
            public UnitLogic LiveUnit => LunaSpawn.FindOrNull<UnitLogic>(EntityID);
        }

        private readonly LunaGame mRound;
        private readonly int mRoundID;
        private readonly bool mbAutomaticParty;
        private readonly Slot[] mSlots = new Slot[6];
        private readonly ReadOnlyCollection<Slot> mReadOnlySlots;
        private readonly HashSet<int> mOwnedIds = new HashSet<int>();
        private readonly HashSet<int> mPendingIds = new HashSet<int>();
        private readonly List<int> mRetiredIds = new List<int>();
        private bool mbStarted;
        private bool mbStopped;
        private int mGold;
        private int mMana;
        private int mSummonSerial;
        private double mGoldFraction;
        private double mManaFraction;
        public int MaxGold => 100;
        public int MaxMana => 100;
        public int Gold
        {
            get => mGold; set => mGold = Mathf.Clamp(value, 0, MaxGold);
        }
        public int Mana
        {
            get => mMana; set => mMana = Mathf.Clamp(value, 0, MaxMana);
        }
        public int PendingCount => mPendingIds.Count;
        public int SummonsCompleted
        {
            get; private set;
        }
        public IReadOnlyList<Slot> SlotsReadOnly => mReadOnlySlots;
        private bool IsCombat => mbStarted && !mbStopped && mRound.IsActive && mRound.RoundID == mRoundID && !mRound.IsStageStopped;

        public LunaBattleRoster(LunaGame owner)
        {
            mRound = (((owner) is { } coalescedValue1) ? (LunaGame)coalescedValue1 : throw new ArgumentNullException(nameof(owner)));
            mRoundID = owner.RoundID;
            Gold = owner.Definition.Row.StartGold;
            Mana = owner.Definition.Row.StartMana;
            if (mRoundID <= 0)
            {
                throw new ArgumentException("Roster requires an initialized round.", nameof(owner));
            }

            mbAutomaticParty = LunaSession.Current != null && LunaSession.Current.bDoNotSummonMode;
            List<string> deck = LunaDataTable.Instance.playerData.UnitNamesInDeck;
            if (deck == null || deck.Count != mSlots.Length)
            {
                throw new InvalidOperationException("A battle roster requires six selected deck slots.");
            }

            for (int i = 0; i < mSlots.Length; i++)
            {
                Slot slot = mSlots[i] = new Slot();
                if (string.IsNullOrEmpty(deck[i]))
                {
                    continue;
                }

                string resource = (i < 4 ? "Prefabs/01Heroes/" : "Prefabs/02Soldiers/") + deck[i];
                slot.Prefab = Resources.Load<GameObject>(resource);
                if (slot.Prefab == null)
                {
                    throw new InvalidOperationException("Selected roster prefab is missing: " + resource);
                }

                UnitView view = slot.Prefab.GetComponent<UnitView>();
                if (view == null || view.Definition == null)
                {
                    throw new InvalidOperationException("Selected roster unit has no authored definition: " + resource);
                }

                slot.Definition = view.Data;
                slot.Cooldown = Mathf.Max(0f, slot.Definition.SpawnDelayTime);
                slot.Remaining = slot.Cooldown;
            }
            mReadOnlySlots = Array.AsReadOnly(mSlots);
        }

        public Slot GetSlot(int index)
        {
            if (index < 0 || index >= mSlots.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return mSlots[index];
        }

        public void StartCombat()
        {
            if (mbStarted || mbStopped || !mRound.IsActive)
            {
                return;
            }

            mbStarted = true;
            if (!mbAutomaticParty)
            {
                return;
            }
            // Dungeon04 receives its selected party once. Closing/reopening a HUD has no effect.
            for (int i = 0; i < mSlots.Length; i++)
            {
                if (mSlots[i].Prefab != null)
                {
                    requestSummon(mSlots[i], partyPosition(), 0);
                }
            }
        }

        public void Tick(float elapsed)
        {
            if (!IsCombat || elapsed == 0f)
            {
                return;
            }

            if (elapsed < 0f || float.IsNaN(elapsed) || float.IsInfinity(elapsed))
            {
                throw new ArgumentOutOfRangeException(nameof(elapsed));
            }

            foreach (Slot slot in mSlots)
            {
                slot.Remaining = Mathf.Max(0f, slot.Remaining - elapsed * 5f);
            }

            var player = mRound.Player as PlayerLogic;
            float income = 1f + Defined.ADD_GOLD_SPEED_VALUE * (LunaDataTable.Instance.playerData.GoldSpeedLevel + ((((player?.Abilities?.GoldBonus) is { } coalescedValue2) ? (float)coalescedValue2 : (float)(0f))));
            income *= 1f + HeroPartyEffects.GoldBonusForRound(mRoundID) / 100f;
            income *= (((player?.Abilities?.IncomeMultiplier) is { } coalescedValue3) ? (float)coalescedValue3 : (float)(1f));
            if (player is RichPlayerLogic rich)
            {
                income *= rich.IncomeMultiplier;
            }

            if (float.IsNaN(income) || float.IsInfinity(income))
            {
                throw new InvalidOperationException("Non-finite battle income.");
            }

            mGoldFraction += elapsed * 2d * Mathf.Max(0f, income);
            mManaFraction += elapsed * 2d;
            double earnedGold = Math.Floor(mGoldFraction);
            double earnedMana = Math.Floor(mManaFraction);
            mGoldFraction -= earnedGold;
            mManaFraction -= earnedMana;
            // Limit conversion before casting so even a large diagnostic timestep cannot overflow.
            Gold += (int)Math.Min(MaxGold, earnedGold);
            Mana += (int)Math.Min(MaxMana, earnedMana);
            mRetiredIds.Clear();
            foreach (int id in mOwnedIds)
            {
                if (!mPendingIds.Contains(id) && LunaSpawn.FindOrNull<UnitLogic>(id) == null)
                {
                    mRetiredIds.Add(id);
                }
            }

            foreach (int id in mRetiredIds)
            {
                mOwnedIds.Remove(id);
            }
        }

        public bool CanSummon(int index)
        {
            if (!IsCombat || mbAutomaticParty || index < 0 || index >= mSlots.Length)
            {
                return false;
            }

            Slot slot = mSlots[index];
            return slot.Prefab != null && slot.Definition != null && !slot.IsPending && slot.Remaining <= 0f
                && Gold >= Mathf.Max(0, slot.Definition.Price)
                && (slot.Definition.UnitType != EUnitType.Hero || slot.LiveUnit == null);
        }

        public bool TrySummon(int index)
        {
            if (!CanSummon(index))
            {
                return false;
            }

            Vector3 position = Defined.AllyTowerPosition;
            position.z = 0.00001f * ++mSummonSerial;
            return requestSummon(mSlots[index], position, Mathf.Max(0, mSlots[index].Definition.Price));
        }

        private Vector3 partyPosition()
        {
            Vector3 position = Defined.AllyTowerPosition;
            if (mRound is EndlessDungeon endless && endless.ShouldRandomizeYDistance)
            {
                float y = UnityEngine.Random.Range(-0.3f, 1f);
                position.y += y;
                position.z += y;
            }
            else
            {
                position.z = UnityEngine.Random.Range(0.00001f, 0.10001f);
            }

            return position;
        }

        private bool requestSummon(Slot slot, Vector3 position, int price)
        {
            if (mbStopped || !mRound.IsActive || slot.IsPending)
            {
                return false;
            }

            UnitData data = UnitData.CreateFrom(slot.Prefab.GetComponent<UnitView>(), position);
            data.RoundID = mRoundID;
            data.HealthMultiplier = data.AttackMultiplier = LunaEconomy.RankCombatMultiplier(data.Rank);
            data.Rotation = Quaternion.identity;
            data.InitialMode = mRound.IsStageStopped ? EUnitSpawnMode.Staged : EUnitSpawnMode.Battle;
            int id = data.ID;
            bool bSettled = false;
            bool bFailedSynchronously = false;
            Gold -= price;
            slot.EntityID = id;
            slot.IsPending = true;
            slot.Remaining = slot.Cooldown;
            mOwnedIds.Add(id);
            mPendingIds.Add(id);
            Action<string> fail = error =>
            {
                if (bSettled)
                {
                    return;
                }

                bSettled = true;
                bFailedSynchronously = true;
                mPendingIds.Remove(id);
                mOwnedIds.Remove(id);
                if (slot.EntityID == id)
                {
                    slot.IsPending = false;
                    slot.EntityID = 0;
                    slot.Remaining = 0f;
                }
                if (!mbStopped)
                {
                    Gold += price;
                }

                Debug.LogError("Round " + mRoundID + " unit summon failed: " + error);
            };
            try
            {
                LunaSpawn.Show<UnitLogic>(slot.Prefab, data, actor =>
                {
                    if (bSettled)
                    {
                        actor.SafeHide();
                        return;
                    }
                    bSettled = true;
                    mPendingIds.Remove(id);
                    if (slot.EntityID == id)
                    {
                        slot.IsPending = false;
                    }

                    if (mbStopped || !mRound.IsActive || mRound.RoundID != mRoundID || actor.SpawnData == null || actor.SpawnData.RoundID != mRoundID)
                    {
                        mOwnedIds.Remove(id);
                        actor.SafeHide();
                        return;
                    }
                    actor.unitState.bIsLobbyMove = mRound.IsStageStopped;
                    SummonsCompleted++;
                    actor.Data.InitialMode = mRound.IsStageStopped ? EUnitSpawnMode.Staged : EUnitSpawnMode.Battle;
                    // The slot already holds its new native ID. No UI availability controls this lifetime.
                }, fail);
            }
            catch
            {
                if (!bSettled)
                {
                    bSettled = true;
                    mPendingIds.Remove(id);
                    mOwnedIds.Remove(id);
                    if (slot.EntityID == id)
                    {
                        slot.IsPending = false;
                        slot.EntityID = 0;
                        slot.Remaining = 0f;
                    }
                    if (!mbStopped)
                    {
                        Gold += price;
                    }
                }
                throw;
            }
            return !bFailedSynchronously;
        }

        public void Shutdown()
        {
            if (mbStopped)
            {
                return;
            }

            mbStopped = true;
            foreach (int id in mOwnedIds)
            {
                LunaSpawn.Cancel(id);
            }

            mOwnedIds.Clear();
            mPendingIds.Clear();
            foreach (Slot slot in mSlots)
            {
                slot.IsPending = false;
                slot.EntityID = 0;
            }
        }
    }
}
