using GameFramework;
using GameFramework.Event;

namespace Luna.Gameplay
{
    /// <summary>A completed player life. The current battle procedure decides whether and when to respawn.</summary>
    public sealed class PlayerDiedEventArgs : GameEventArgs
    {
        public static readonly int EVENT_ID = typeof(PlayerDiedEventArgs).GetHashCode();
        public override int ID => EVENT_ID;
        public int EntityID
        {
            get; private set;
        }
        public int RoundID
        {
            get; private set;
        }
        public int AllyTowerID
        {
            get; private set;
        }
        public float RespawnDelay
        {
            get; private set;
        }
        public static PlayerDiedEventArgs Create(int entityID, int roundID, int allyTowerID, float respawnDelay)
        {
            PlayerDiedEventArgs args = ReferencePool.Acquire<PlayerDiedEventArgs>();
            args.EntityID = entityID;
            args.RoundID = roundID;
            args.AllyTowerID = allyTowerID;
            args.RespawnDelay = respawnDelay;
            return args;
        }
        public override void Clear()
        {
            EntityID = RoundID = AllyTowerID = 0;
            RespawnDelay = 0f;
        }
    }
}
