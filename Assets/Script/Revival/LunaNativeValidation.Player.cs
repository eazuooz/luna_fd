#if UNITY_EDITOR || DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Luna.Gameplay;
using GameFramework;
using GameFramework.Setting;
using UnityEngine;
using UnityEngine.Profiling;
using UnityGameFramework.Runtime;

public sealed partial class LunaNativeValidation
{
    private string PlayerOutputDirectory => Path.GetDirectoryName(mReportPath);
    [Serializable]
    private sealed class PersistenceFixture
    {
        public string nonce;
        public string unit;
        public string stage;
        public int gold;
        public int stone;
        public int unitLevel;
        public int cards;
        public int itemId;
        public int items;
        public bool sound;
        public string[] deck;
        public string[] skills;
        public int skin;
    }
    private readonly List<string> mPlayerDiagnosticFailures = new List<string>();
    private bool mbSimulatedHeld;
    private bool mbSimulatedLeft;
    private bool mbSimulatedRight;
    private UIPlayer mSimulatedUI;

    private void LateUpdate()
    {
        if (mbSimulatedHeld && mSimulatedUI)
        {
            applyKeyboard(mSimulatedUI, mbSimulatedLeft, mbSimulatedRight);
        }
    }
    private static void applyKeyboard(UIPlayer ui, bool bLeft, bool bRight)
    {
        require(ui != null, "The normal keyboard movement form is unavailable.");
        ui.ApplyKeyboardMovement(bLeft, bRight);
    }
    private IEnumerator playerProbe(string mode)
    {
        yield return boot();
        if (mode == "seed")
        {
            beginCase("persistence", "write-first-process");
            PlayerData player = LunaDataTable.Instance.playerData;
            PersistenceFixture initializedValue = new PersistenceFixture();
            initializedValue.nonce = Guid.NewGuid().ToString("N");
            initializedValue.gold = 246813;
            initializedValue.stone = 1357;
            initializedValue.deck = new[] { "Alice", "Lene", "Dren", "Tira", "PorongArcher", "PorongSword" };
            initializedValue.skills = new[] { "Thunder", "Healing", "FireBall" };
            initializedValue.skin = 1;
            initializedValue.stage = "Stage01-02";
            initializedValue.unit = "Alice";
            initializedValue.unitLevel = 3;
            initializedValue.cards = 7;
            initializedValue.itemId = LunaDataTable.Instance.itemTable.Keys.OrderBy(i => i).First();
            initializedValue.items = 5;
            initializedValue.sound = false;
            PersistenceFixture fixture = initializedValue;
            player.Gold = fixture.gold;
            player.StarStone = fixture.stone;
            player.UnitNamesInDeck = fixture.deck.ToList();
            player.equippedSkill = fixture.skills.ToList();
            player.SkinType = (PlayerData.ELunaSkin)fixture.skin;
            player.SaveStageName = fixture.stage;
            LunaDataTable.Instance.UnitTable[fixture.unit].Level = fixture.unitLevel;
            LunaDataTable.Instance.UnitTable[fixture.unit].cardCount = fixture.cards;
            LunaDataTable.Instance.itemTable[fixture.itemId].itemCount = fixture.items;
            LunaDataTable.Instance.StageTable["Stage01-01"].bCleared = true;
            ISettingManager settings = GameFrameworkEntry.GetModule<ISettingManager>();
            settings.SetBool("Luna.Sound.Enabled", fixture.sound);
            settings.SetString("Luna.Validation.Nonce", fixture.nonce);
            require(LunaRuntimeData.SaveNow(), "Initial process failed to save its fixture.");
            File.WriteAllText(Path.Combine(PlayerOutputDirectory, "persistence-expected.json"), JsonUtility.ToJson(fixture, true));
            endCase("Distinctive progress and sound saved through the real framework setting helper; second process must recover the random nonce and all fields.");
            beginCase("development", "active-cheats-shutdown-save-protection");
            string normalSnapshot = settings.GetString("Luna.Progress.v1");
            require(LunaDeveloperMode.Execute(KeyCode.F3) && LunaDeveloperMode.Execute(KeyCode.F4) &&
                LunaDeveloperMode.Execute(KeyCode.F6) && LunaRuntimeData.SaveNow() &&
                player.Gold >= 1000000 && settings.GetString("Luna.Progress.v1") == normalSnapshot,
                "Active developer changes escaped the normal progress checkpoint before shutdown.");
            endCase("This process exits with developer cheats active; the next process must recover the original normal progress and disabled cheats.");
            yield break;
        }
        require(mode == "verify" || mode == "diagnostics", "Unknown player validation mode: " + mode);
        if (mode == "verify")
        {
            beginCase("persistence", "read-second-process");
            string path = Path.Combine(PlayerOutputDirectory, "persistence-expected.json");
            require(File.Exists(path), "First-process expected fixture is missing.");
            PersistenceFixture expected = JsonUtility.FromJson<PersistenceFixture>(File.ReadAllText(path));
            PlayerData player = LunaDataTable.Instance.playerData;
            ISettingManager settings = GameFrameworkEntry.GetModule<ISettingManager>();
            require(settings.GetString("Luna.Validation.Nonce", "") == expected.nonce, "Second process did not load the first process's save.");
            require(!LunaDeveloperMode.IsActive && !LunaDeveloperMode.IsInfiniteMoneyEnabled && !LunaDeveloperMode.IsInvincible,
                "Developer cheats survived process restart.");
            require(player.Gold == expected.gold && player.StarStone == expected.stone && player.SkinType == (PlayerData.ELunaSkin)expected.skin &&
                player.SaveStageName == expected.stage && player.UnitNamesInDeck.SequenceEqual(expected.deck) && player.equippedSkill.SequenceEqual(expected.skills), "Cross-process player progress mismatch.");
            require(LunaDataTable.Instance.UnitTable[expected.unit].Level == expected.unitLevel && LunaDataTable.Instance.UnitTable[expected.unit].cardCount == expected.cards &&
                LunaDataTable.Instance.itemTable[expected.itemId].itemCount == expected.items && LunaDataTable.Instance.StageTable["Stage01-01"].bCleared, "Cross-process unit/item/stage mismatch.");
            require(settings.GetBool("Luna.Sound.Enabled", true) == expected.sound && AudioListener.volume == 0f, "Cross-process saved mute did not apply.");
            endCase("A separate executable process restored the nonce, gold/stones, deck, skills, skin, stage clear, unit growth, inventory and muted listener.");
        }
        string requestedSection = (((Environment.GetEnvironmentVariable("LUNA_PLAYER_SECTION")) is { } coalescedValue1) ? (string)coalescedValue1 : (string)("all"));
        require(new[] { "all", "persistence", "audio", "input", "render", "soak", "level-design" }.Contains(requestedSection), "Unknown Windows probe section: " + requestedSection);
        require(requestedSection != "persistence" || mode == "verify", "Persistence verification requires the separate seed/verify process pair.");
        if (requestedSection == "level-design")
        {
            yield return levelDesignContracts();
            yield return designPanelCaptures();
            yield break;
        }
        if (requestedSection == "all" || requestedSection == "audio")
        {
            yield return independent(lobbyAudioOutput());
        }

        if (requestedSection == "all" || requestedSection == "audio" || requestedSection == "input" || requestedSection == "render" || requestedSection == "soak")
        {
            yield return loadStage("Stage01-01");
        }

        try
        {
            if (requestedSection == "all" || requestedSection == "audio")
            {
                yield return independent(audioOutput());
            }

            if (requestedSection == "all" || requestedSection == "input")
            {
                yield return independent(keyboardMovement());
            }

            if (requestedSection == "all" || requestedSection == "render")
            {
                yield return independent(resolutionCaptures());
            }

            if (requestedSection == "all" || requestedSection == "soak")
            {
                yield return independent(soak());
            }
        }
        finally { mReport.errors.AddRange(mPlayerDiagnosticFailures); mPlayerDiagnosticFailures.Clear(); }
    }
    // Measurement failures are recorded per case and reconciled at the end of this probe.
    // Unexpected Unity errors still reach the main driver's fail-fast logger immediately.
    private IEnumerator independent(IEnumerator routine)
    {
        var stack = new Stack<IEnumerator>();
        stack.Push(routine);
        try
        {
            while (stack.Count > 0)
            {
                object yielded = null;
                Exception failure = null;
                try
                {
                    IEnumerator next = stack.Peek();
                    if (!next.MoveNext())
                    {
                        stack.Pop();
                        (next as IDisposable)?.Dispose();
                        continue;
                    }
                    else
                    {
                        yielded = next.Current;
                    }
                }
                catch (Exception error) { failure = error; }
                if (failure != null)
                {
                    mPlayerDiagnosticFailures.Add((mCurrent == null ? "diagnostic" : mCurrent.group + "/" + mCurrent.name) + ": " + failure);
                    if (mCurrent != null)
                    {
                        mCurrent.finishedUtc = DateTime.UtcNow.ToString("O");
                        mCurrent.seconds = Time.realtimeSinceStartup - mCaseStarted;
                        mCurrent.detail = "Failed or unavailable; later independent Windows probes may continue.";
                        mCurrent.success = false;
                        mCurrent.observations.Add(failure.Message);
                    }
                    saveReport();
                    mCurrent = null;
                    yield break;
                }
                if (yielded is IEnumerator nested)
                {
                    stack.Push(nested);
                }
                else if (stack.Count > 0)
                {
                    yield return yielded;
                }
            }
        }
        finally
        {
            while (stack.Count > 0)
            {
                try
                {
                    (stack.Pop() as IDisposable)?.Dispose();
                }
                catch (Exception error) { mPlayerDiagnosticFailures.Add("Windows fixture cleanup: " + error); }
            }
        }
    }

    private IEnumerator measureRms(Action<float, double> result)
    {
        return measureRms(result, 1.5f);
    }

    private IEnumerator measureRms(Action<float, double> result, float duration)
    {
        var data = new float[1024];
        double sum = 0;
        long samples = 0;
        double dsp = AudioSettings.dspTime;
        float start = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - start < duration)
        {
            AudioListener.GetOutputData(data, 0);
            foreach (float sample in data)
            {
                sum += sample * sample;
                samples++;
            }
            yield return new WaitForSecondsRealtime(0.05f);
        }
        result((float)Math.Sqrt(sum / Math.Max(1, samples)), AudioSettings.dspTime - dsp);
    }
    private static void setSound(bool bOn)
    {
        UIGameOption option = active<UIGameOption>();
        require(option, "Sound option component missing.");
        bool bCurrentState = GameFrameworkEntry.GetModule<ISettingManager>().GetBool("Luna.Sound.Enabled", true);
        if (bCurrentState != bOn)
        {
            option.OnClickSoundOnOff();
        }

        require(AudioListener.volume == (bOn ? 1f : 0f), "Sound UI action did not apply listener volume.");
    }
    private IEnumerator lobbyAudioOutput()
    {
        beginCase("audio", "actual-lobby-track");
        yield return ensureFixtureLobby();
        yield return until(() => active<UIGameOption>() != null, "Lobby sound controls initialized");
        bool bSaved = GameFrameworkEntry.GetModule<ISettingManager>().GetBool("Luna.Sound.Enabled", true);
        try
        {
            setSound(true);
            yield return until(() => FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude)
                .Any(source => source.isPlaying && source.clip != null && source.clip.name == "LunaLobby"),
                "Native lobby music load and playback");
            yield return new WaitForSecondsRealtime(0.5f);
            float rms = 0f;
            yield return measureRms((value, clock) => rms = value);
            require(rms > 0.00001f, "The authored lobby track is silent at the listener.");
            mCurrent.observations.Add("Actual LunaLobby listener RMS=" + rms.ToString("R"));
            endCase("Native lobby music produced nonzero listener PCM without an injected tone.");
        }
        finally { setSound(bSaved); }
    }

    private IEnumerator audioOutput()
    {
        beginCase("audio", "listener-pcm-rms-on-off-on");
        bool bSaved = GameFrameworkEntry.GetModule<ISettingManager>().GetBool("Luna.Sound.Enabled", true);
        AudioSource source = null;
        AudioClip tone = null;
        try
        {
            setSound(true);
            yield return until(() => FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude).Any(a => a.isPlaying && a.clip), "Live native battle music or effects", 30f);
            int playing = FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude).Count(a => a.isPlaying && a.clip);
            float normal = 0;
            double clock = 0;
            yield return measureRms((r, d) => { normal = r; clock = d; });
            mCurrent.observations.Add("Live game audio: playing clip sources=" + playing + ", listener RMS=" + normal.ToString("R") + ", DSP elapsed=" + clock.ToString("R"));
            require(clock > 0.5, "Audio DSP clock did not advance in this process.");
            require(normal > 0.00001f, "The actual battle track is silent at the listener.");
            int sampleRate = AudioSettings.outputSampleRate;
            require(sampleRate > 0, "No audio output sample rate.");
            // Known PCM separates actual mixer/mute behavior from a quiet part of the authored music.
            tone = AudioClip.Create("Validation PCM fixture", sampleRate, 1, sampleRate, false);
            float[] samples = new float[sampleRate];
            for (int i = 0; i < samples.Length; i++)
            {
                samples[i] = 0.02f * Mathf.Sin(2f * Mathf.PI * 440f * i / sampleRate);
            }

            tone.SetData(samples, 0);
            source = gameObject.AddComponent<AudioSource>();
            source.clip = tone;
            source.loop = true;
            source.spatialBlend = 0;
            source.Play();
            yield return new WaitForSecondsRealtime(0.3f);
            float on = 0;
            float off = 0;
            float resumed = 0;
            yield return measureRms((r, d) => on = r);
            setSound(false);
            yield return new WaitForSecondsRealtime(0.2f);
            yield return measureRms((r, d) => off = r);
            setSound(true);
            yield return new WaitForSecondsRealtime(0.2f);
            yield return measureRms((r, d) => resumed = r);
            mCurrent.observations.Add("PCM fixture + mix RMS on=" + on.ToString("R") + ", muted=" + off.ToString("R") + ", restored=" + resumed.ToString("R") + ", sampleRate=" + sampleRate);
            require(on > 0.00001f && resumed > 0.00001f, "Listener PCM output remained silent despite a playing known tone; audio output is unverified in this environment.");
            require(off <= Math.Max(on, resumed) * 0.02f + 0.000001f, "Mute did not suppress measured listener PCM output.");
            endCase("Actual sound button and persisted setting exercised; DSP clock and listener output RMS measured. This is signal measurement, not a claim that speakers were heard.");
        }
        finally
        {
            if (source != null)
            {
                source.Stop();
                Destroy(source);
            }
            if (tone != null)
            {
                Destroy(tone);
            }

            setSound(bSaved);
        }
    }
    private IEnumerator keyboardMovement()
    {
        beginCase("input", "normal-handler-held-and-release");
        UIPlayer ui = active<UIPlayer>();
        GameObject player = LunaSession.Current.LunaPlayer;
        PlayerLogic controller = UnitLogic.From(player) as PlayerLogic;
        require(controller != null, "Native PlayerLogic is missing.");
        applyKeyboard(ui, true, false);
        require(controller.Moving == -1, "Left handler did not request left movement.");
        applyKeyboard(ui, true, true);
        require(controller.Moving == 0, "Opposed keys were not neutral.");
        applyKeyboard(ui, false, true);
        require(controller.Moving == 1, "Releasing one opposed key did not continue right.");
        applyKeyboard(ui, false, false);
        require(controller.Moving == 0, "Releasing both keys did not stop keyboard movement.");
        LunaSession.Current.LunaPlayer = null;
        try
        {
            applyKeyboard(ui, true, false);
            applyKeyboard(ui, false, false);
        }
        finally { LunaSession.Current.LunaPlayer = player; }
        float startX = player.transform.position.x;
        mSimulatedUI = ui;
        mbSimulatedLeft = false;
        mbSimulatedRight = true;
        mbSimulatedHeld = true;
        try
        {
            yield return new WaitForSecondsRealtime(1f);
        }
        finally { mbSimulatedHeld = false; if (ui != null) { applyKeyboard(ui, false, false); } mSimulatedUI = null; }
        float displacement = player.transform.position.x - startX;
        mCurrent.observations.Add("One-second repeated normal handler requested right; measured world displacement=" + displacement.ToString("R"));
        require(displacement > 0.02f, "Repeated held handler did not move the real player.");
        endCase("Normal input handler left/right/opposed/release/null-player cases and one-second movement measured programmatically; no OS key hold or physical input is claimed.");
    }
    private IEnumerator resolutionCaptures()
    {
        string renderMode = (((Environment.GetEnvironmentVariable("LUNA_RENDER_MODE")) is { } coalescedValue2) ? (string)coalescedValue2 : (string)("backbuffer"));
        require(renderMode == "backbuffer" || renderMode == "offscreen", "Unknown render measurement mode: " + renderMode);
        bool bExplicitOffscreen = renderMode == "offscreen";
        require(SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null, "Rendering requires a real graphics device, not -nographics.");
        int oldWidth = Screen.width;
        int oldHeight = Screen.height;
        FullScreenMode oldMode = Screen.fullScreenMode;
        int[][] sizes = { new[] { 1280, 720 }, new[] { 1920, 1080 }, new[] { 1024, 768 } };
        try
        {
            foreach (int[] size in sizes)
            {
                beginCase("render", renderMode + "-" + size[0] + "x" + size[1]);
                Screen.SetResolution(size[0], size[1], false);
                yield return new WaitForSecondsRealtime(2f);
                mCurrent.observations.Add("Requested=" + size[0] + "x" + size[1] + "; reported Screen=" + Screen.width + "x" + Screen.height + "; mode=" + renderMode);
                if (!bExplicitOffscreen)
                {
                    require(Screen.width == size[0] && Screen.height == size[1], "Requested backbuffer resolution was not applied.");
                }

                if (!bExplicitOffscreen)
                {
                    Canvas.ForceUpdateCanvases();
                    measureCriticalUiBounds(size[0], size[1]);
                }
                Texture2D capture = bExplicitOffscreen ? captureOffscreen(size[0], size[1]) : ScreenCapture.CaptureScreenshotAsTexture();
                try
                {
                    require(capture && capture.width == size[0] && capture.height == size[1], "Render capture size mismatch.");
                    Color32[] pixels = capture.GetPixels32();
                    double sum = 0;
                    double squares = 0;
                    int visible = 0;
                    foreach (Color32 pixel in pixels)
                    {
                        double luma = (pixel.r + pixel.g + pixel.b) / (3.0 * 255);
                        sum += luma;
                        squares += luma * luma;
                        if (luma > 0.02)
                        {
                            visible++;
                        }
                    }
                    double variance = squares / pixels.Length - Math.Pow(sum / pixels.Length, 2);
                    string path = Path.Combine(PlayerOutputDirectory, "render-" + renderMode + "-" + size[0] + "x" + size[1] + ".png");
                    File.WriteAllBytes(path, capture.EncodeToPNG());
                    mCurrent.observations.Add("Captured PNG=" + path);
                    require(visible > pixels.Length / 20 && variance > 0.0001, "Captured render is blank or nearly uniform.");
                    require(mRenderBoundsFailures.Count == 0, "Critical HUD rectangles exceed render bounds: " + string.Join("; ", mRenderBoundsFailures));
                    foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
                    {
                        require(canvas.pixelRect.width > 0 && canvas.pixelRect.height > 0, "Active UI canvas has zero render area.");
                    }

                    mCurrent.observations.Add("PNG=" + path + "; nonblack=" + visible + "/" + pixels.Length + "; luminance variance=" + variance.ToString("R"));
                    endCase(bExplicitOffscreen
                        ? "Explicit offscreen pipeline render and critical HUD rectangle bounds measured at requested target dimensions; overlay canvases temporarily camera-space. This does not validate the OS window/backbuffer or unchanged overlay layout. PNG inspection remains separate."
                        : "Graphics-enabled hidden player backbuffer captured; dimensions, nonblank pixels, critical HUD rectangle bounds and active canvas areas verified. PNG inspection is separate from pixel assertions.");
                }
                finally
                {
                    if (capture != null)
                    {
                        Destroy(capture);
                    }
                }
            }
        }
        finally { Screen.SetResolution(oldWidth, oldHeight, oldMode); }
    }
    private IEnumerator soak()
    {
        int seconds = 300;
        string requested = Environment.GetEnvironmentVariable("LUNA_VALIDATION_SOAK_SECONDS");
        if (!string.IsNullOrEmpty(requested))
        {
            seconds = Math.Max(10, Math.Min(7200, int.Parse(requested, System.Globalization.CultureInfo.InvariantCulture)));
        }

        beginCase("soak", seconds + "-seconds-scene-combat-cycles");
        float start = Time.realtimeSinceStartup;
        int cycles = 0;
        long peak = 0;
        long initial = Profiler.GetTotalAllocatedMemoryLong();
        int lobbyEntities = -1;
        int lobbyFsms = -1;
        int lobbyForms = -1;
        while (Time.realtimeSinceStartup - start < seconds)
        {
            if (LunaScenes.CurrentScene != "Game" || !active<UIPlayer>())
            {
                yield return loadStage("Stage01-01");
            }

            float battle = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - battle < 20f && Time.realtimeSinceStartup - start < seconds)
            {
                UIResult result = active<UIResult>();
                if (result)
                {
                    result.ReStage();
                    yield return new WaitForSecondsRealtime(8f);
                }
                peak = Math.Max(peak, Profiler.GetTotalAllocatedMemoryLong());
                yield return new WaitForSecondsRealtime(0.5f);
            }
            int retiredRound = LunaScenes.CurrentGame != null ? LunaScenes.CurrentGame.RoundID : 0;
            LunaScenes.Load("Lobby");
            yield return until(() => LunaScenes.CurrentScene == "Lobby" && !LunaScenes.IsTransitioning &&
                active<UILobby>() != null && active<UILobby>().IsProfileReady, "Soak lobby presentation ready");
            yield return until(() => LunaSpawn.PendingCount == 0 && !entities().Any(e => e.SpawnData != null && e.SpawnData.RoundID == retiredRound), "Soak retired round and pending loads");
            yield return new WaitForSecondsRealtime(2f);
            yield return until(() => !LunaScenes.IsTransitioning && LunaSpawn.PendingCount == 0, "Soak settled native ownership");
            checkOwnership();
            assertEntityDataOwnershipBalance("Soak lobby cycle " + (cycles + 1));
            int fsms = GameEntry.GetComponentOrNull<FsmComponent>().Count;
            int forms = GameEntry.GetComponentOrNull<UIComponent>().GetAllLoadedUIForms().Length;
            if (lobbyEntities < 0)
            {
                lobbyEntities = entities().Length;
                lobbyFsms = fsms;
                lobbyForms = forms;
            }
            require(entities().Length <= lobbyEntities && fsms <= lobbyFsms && forms <= lobbyForms, "Soak accumulated native entities, FSMs or UI forms after lobby return.");
            require(!LunaSession.Current.ObjectSounds.Any(s => !s), "Soak retained destroyed AudioSources in the gameplay registry.");
            cycles++;
        }
        mCurrent.observations.Add("cycles=" + cycles + "; actualSeconds=" + (Time.realtimeSinceStartup - start).ToString("R") +
            "; initialAllocatedBytes=" + initial + "; peakAllocatedBytes=" + peak + "; finalAllocatedBytes=" + Profiler.GetTotalAllocatedMemoryLong() + "; finalNativeEntities=" + entities().Length);
        endCase("Timed real scene/combat loops completed with no logged errors, stable lobby native entity/FSM/UI counts, exact EntityData reference usage matching live native owners, and no destroyed sound-registry entries. Memory sampled, not a proof of unlimited-session leak freedom.");
    }
}
#endif
