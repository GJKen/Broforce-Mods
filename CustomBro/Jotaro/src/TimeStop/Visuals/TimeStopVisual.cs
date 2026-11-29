using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace JotaroMod
{
    // Rebuild the AE reference's ripple, mesh warp, radial blur and color stages
    // with the game's existing sprite/color shaders; no Unity asset bundle needed.
    [ImageEffectTransformsToLDR]
    public sealed class TimeStopVisual : MonoBehaviour
    {
        private Material screenMaterial;
        private Material colorMaterial;
        private Material lutBlendMaterial;
        private Material playerMaterial;
        private readonly Dictionary<Material, Material> playerCaptureMaterials = new Dictionary<Material, Material>();
        private CommandBuffer playerPass;
        private RenderTexture playerColors;
        private bool hasColoredPlayers;
        private Texture2D normalLut;
        private Texture2D frozenLut;
        private Texture2D invertedLut;
        private Texture2D warmLut;
        private Texture2D darkLut;
        private Camera effectCamera;
        private Camera playerCamera;
        private AudioSource releaseAudio;
        private AudioClip releaseClip;
        private Transform caster;
        private float releaseDuration;
        private bool releaseAudioPaused;
        private float elapsed;
        private float activationDuration;
        private float remaining;
        private float releaseTime = -1f;
        private bool activating;
        private Vector3 origin;

        internal bool RecoveryComplete { get { return releaseTime >= releaseDuration; } }

        internal static TimeStopVisual Create(Vector3 position, float duration, AudioClip endClip,
            float releaseSpeed, Transform actor)
        {
            // EffectsCamera renders fire and helicopter rotors after MainCam.
            // Grade the composed world here, before the gameplay/UI cameras.
            Camera camera = CameraController.instance.effectsamera;
            if (camera == null) return null;
            // Recasting during the previous outro reuses its camera effect.
            TimeStopVisual existing = camera.GetComponent<TimeStopVisual>();
            if (existing != null)
            {
                existing.BeginCast(position, duration, endClip, releaseSpeed, actor);
                return existing;
            }
            TimeStopVisual visual = camera.gameObject.AddComponent<TimeStopVisual>();
            visual.effectCamera = camera;
            visual.playerCamera = CameraController.instance.groundCamera;
            visual.screenMaterial = new Material(Shader.Find("Sprites/Default"));
            visual.screenMaterial.hideFlags = HideFlags.HideAndDontSave;
            // A camera image is RGB content, not a sprite opacity mask. Force
            // opaque texture alpha so framebuffer alpha cannot hide the warp.
            visual.screenMaterial.EnableKeyword("ETC1_EXTERNAL_ALPHA");
            visual.screenMaterial.SetTexture("_AlphaTex", Texture2D.whiteTexture);
            visual.screenMaterial.SetFloat("_EnableExternalAlpha", 1f);
            string suffix = QualitySettings.activeColorSpace == ColorSpace.Linear ? "Linear" : string.Empty;
            visual.colorMaterial = new Material(Shader.Find("Hidden/Amplify Color/Base" + suffix));
            visual.colorMaterial.hideFlags = HideFlags.HideAndDontSave;
            visual.colorMaterial.EnableKeyword("AC_QUALITY_STANDARD");
            visual.lutBlendMaterial = new Material(Shader.Find("Hidden/Amplify Color/BlendCache"));
            visual.lutBlendMaterial.hideFlags = HideFlags.HideAndDontSave;
            visual.playerMaterial = new Material(Shader.Find("Sprites/Default"));
            visual.playerMaterial.hideFlags = HideFlags.HideAndDontSave;
            visual.playerPass = new CommandBuffer();
            visual.playerPass.name = "Jotaro active player colors";
            // Capture heroes while the ground scene depth still exists. The
            // effects camera clears depth and only renders the effects layer.
            visual.playerCamera.AddCommandBuffer(CameraEvent.BeforeImageEffects, visual.playerPass);
            visual.normalLut = CreateLut(-1);
            visual.frozenLut = CreateLut(0);
            visual.invertedLut = CreateLut(1);
            visual.warmLut = CreateLut(2);
            visual.darkLut = CreateLut(3);
            // The controller is destroyed as soon as the world resumes. Own
            // this source on the visual so the complete outro remains audible.
            visual.releaseAudio = camera.gameObject.AddComponent<AudioSource>();
            visual.releaseAudio.playOnAwake = false;
            visual.releaseAudio.spatialBlend = 0f;
            visual.releaseAudio.dopplerLevel = 0f;
            visual.releaseAudio.bypassEffects = true;
            visual.releaseAudio.volume = 1f;
            visual.releaseAudio.pitch = 1f;
            visual.BeginCast(position, duration, endClip, releaseSpeed, actor);
            return visual;
        }

        internal void BeginCast(Vector3 position, float duration, AudioClip endClip,
            float releaseSpeed, Transform actor)
        {
            origin = position;
            caster = actor;
            activationDuration = duration;
            releaseDuration = duration / Mathf.Clamp(releaseSpeed, 0.25f, 4f);
            releaseClip = endClip;
            releaseAudio.Stop();
            releaseAudioPaused = false;
            elapsed = 0f;
            activating = true;
            releaseTime = -1f;
        }

        internal void SetState(bool isActivating, float seconds)
        {
            activating = isActivating;
            remaining = seconds;
        }

        internal void Release()
        {
            if (releaseTime >= 0f) return;
            releaseTime = 0f;
            activating = false;
            if (caster != null) origin = caster.position + Vector3.up * 8f;
            releaseAudio.clip = releaseClip;
            if (releaseClip != null) releaseAudio.Play();
        }

        private void Update()
        {
            bool paused = PauseController.pauseStatus != PauseStatus.UnPaused || Time.timeScale <= 0f;
            if (releaseTime >= 0f && paused != releaseAudioPaused)
            {
                releaseAudioPaused = paused;
                if (paused) releaseAudio.Pause();
                else releaseAudio.UnPause();
            }
            if (paused) return;
            if (releaseTime >= 0f)
            {
                releaseTime += Time.unscaledDeltaTime;
                float audioDuration = releaseClip != null ? releaseClip.length : 0f;
                if (releaseTime >= Mathf.Max(releaseDuration, audioDuration)) Destroy(this);
                return;
            }
            elapsed += Time.unscaledDeltaTime;
        }

        private void LateUpdate()
        {
            // Prepare the ground-camera pass before either camera renders.
            playerPass.Clear();
            if (playerColors == null || playerColors.width != effectCamera.pixelWidth ||
                playerColors.height != effectCamera.pixelHeight)
            {
                if (playerColors != null)
                {
                    playerColors.Release();
                    Destroy(playerColors);
                }
                playerColors = new RenderTexture(effectCamera.pixelWidth, effectCamera.pixelHeight,
                    0, RenderTextureFormat.ARGB32);
                playerColors.hideFlags = HideFlags.HideAndDontSave;
                playerColors.filterMode = FilterMode.Point;
                playerColors.wrapMode = TextureWrapMode.Clamp;
                playerColors.Create();
            }
            // This pass runs on GroundCamera, before EffectsCamera clears depth,
            // so opaque scenery still hides characters in the color overlay.
            playerPass.SetRenderTarget(new RenderTargetIdentifier(playerColors),
                new RenderTargetIdentifier(BuiltinRenderTextureType.CameraTarget));
            playerPass.ClearRenderTarget(false, true, Color.clear);
            hasColoredPlayers = false;
            foreach (Player player in HeroController.players)
            {
                if (player == null || player.character == null ||
                    !TimeStopController.CanMove(player.character)) continue;
                foreach (Renderer renderer in player.character.GetComponentsInChildren<Renderer>())
                {
                    if (!renderer.enabled ||
                        (playerCamera.cullingMask & (1 << renderer.gameObject.layer)) == 0) continue;
                    Material[] materials = renderer.sharedMaterials;
                    for (int index = 0; index < materials.Length; index++)
                        if (materials[index] != null)
                        {
                            Material original = materials[index];
                            Material capture;
                            if (!playerCaptureMaterials.TryGetValue(original, out capture))
                            {
                                // Native bro shaders use ColorMask RGB and ZTest
                                // Less: they leave this clear target transparent
                                // and reject the character's own scene depth.
                                // Sprites/Default writes RGBA with ZTest LEqual.
                                capture = new Material(playerMaterial);
                                capture.hideFlags = HideFlags.HideAndDontSave;
                                playerCaptureMaterials.Add(original, capture);
                            }
                            capture.mainTexture = original.mainTexture;
                            capture.mainTextureScale = original.mainTextureScale;
                            capture.mainTextureOffset = original.mainTextureOffset;
                            capture.color = original.HasProperty("_Color") ? original.color : Color.white;
                            playerPass.DrawRenderer(renderer, capture, index, 0);
                            hasColoredPlayers = true;
                        }
                }
            }
            playerPass.SetRenderTarget(BuiltinRenderTextureType.CameraTarget);
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            bool releasing = releaseTime >= 0f;
            // The local deformation uses the same forward curve and strength
            // for both casts and recovery. Only the wave radius runs backward.
            float phase = releasing ? Mathf.Clamp01(releaseTime / releaseDuration) :
                (activationDuration > 0f ? Mathf.Clamp01(elapsed / activationDuration) : 1f);
            if (!releasing && (!activating || phase >= 1f))
            {
                Grade(source, destination, frozenLut, frozenLut, 0f);
                RestorePlayerColors(destination, Vector2.zero, 1f, 0f, 0f, 0f);
                return;
            }
            if ((releasing && phase >= 1f) || (!releasing && phase <= 0f))
            {
                Graphics.Blit(source, destination);
                return;
            }
            Vector3 viewport = effectCamera.WorldToViewportPoint(origin);
            Vector2 center = new Vector2(viewport.x, viewport.y);
            float aspect = (float)source.width / source.height;
            Vector2 farCorner = new Vector2(Mathf.Max(center.x, 1f - center.x) * aspect,
                Mathf.Max(center.y, 1f - center.y));
            float radius = releasing ? TimeStopWave.RecoveryRadius(phase, farCorner.magnitude) :
                TimeStopWave.Radius(TimeStopWave.Expansion(phase), farCorner.magnitude);
            float envelope = !releasing && phase < TimeStopWave.ChargeEnd ? 0f : Mathf.Sin(phase * Mathf.PI);
            RenderTexture warped = RenderTexture.GetTemporary(source.width, source.height, 0, source.format);
            RenderTexture monochrome = null;
            try
            {
                Warp(source, warped, center, aspect, radius, phase, envelope, screenMaterial, 7);
                if (releasing)
                {
                    // Restore color only outside the shrinking white rim. Keep
                    // the unswept disk monochrome, including its brief dimming.
                    Graphics.Blit(warped, destination);
                    monochrome = RenderTexture.GetTemporary(source.width, source.height, 0, source.format);
                    Grade(warped, monochrome, phase < 0.2f ? frozenLut : darkLut,
                        phase < 0.2f ? darkLut : frozenLut, phase < 0.2f ?
                        Mathf.SmoothStep(0f, 1f, phase / 0.2f) :
                        Mathf.SmoothStep(0f, 1f, (phase - 0.2f) / 0.8f));
                }
                else if (phase < TimeStopWave.ChargeEnd)
                    Grade(warped, destination, normalLut, warmLut,
                        Mathf.SmoothStep(0f, 1f, phase / 0.15f));
                else if (radius - TimeStopWave.RimHalfWidth >= farCorner.magnitude)
                    Grade(warped, destination, invertedLut, frozenLut,
                        TimeStopWave.FrozenBlend(phase, farCorner.magnitude));
                else
                {
                    Grade(warped, destination, warmLut, warmLut, 0f);
                    monochrome = RenderTexture.GetTemporary(source.width, source.height, 0, source.format);
                    Grade(warped, monochrome, invertedLut, invertedLut, 0f);
                }
                if (releasing || phase >= TimeStopWave.ChargeEnd)
                    DrawWavefront(monochrome, destination, center, aspect, radius, phase, envelope);
            }
            finally
            {
                if (monochrome != null) RenderTexture.ReleaseTemporary(monochrome);
                RenderTexture.ReleaseTemporary(warped);
            }
        }

        private void Grade(RenderTexture source, RenderTexture destination,
            Texture2D from, Texture2D to, float amount)
        {
            RenderTexture blended = null;
            try
            {
                if (from == to) colorMaterial.SetTexture("_RgbTex", from);
                else
                {
                    blended = RenderTexture.GetTemporary(1024, 32, 0,
                        RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
                    blended.filterMode = FilterMode.Bilinear;
                    blended.wrapMode = TextureWrapMode.Clamp;
                    lutBlendMaterial.SetTexture("_RgbTex", from);
                    lutBlendMaterial.SetTexture("_LerpRgbTex", to);
                    lutBlendMaterial.SetFloat("_lerpAmount", amount);
                    Graphics.Blit(from, blended, lutBlendMaterial);
                    colorMaterial.SetTexture("_RgbTex", blended);
                }
                Graphics.Blit(source, destination, colorMaterial, effectCamera.allowHDR ? 1 : 0);
            }
            finally
            {
                if (blended != null) RenderTexture.ReleaseTemporary(blended);
            }
        }

        private void Warp(RenderTexture source, RenderTexture destination, Vector2 center,
            float aspect, float radius, float phase, float envelope, Material material, int samples)
        {
            material.mainTexture = source;
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = destination;
            GL.PushMatrix();
            try
            {
                GL.LoadOrtho();
                // Average seven samples only in the narrow band at the rim.
                int rows = envelope > 0f ? 36 : 1;
                int columns = envelope > 0f ? 64 : 1;
                for (int sample = 0; sample < samples; sample++)
                {
                    material.SetPass(0);
                    GL.Begin(GL.QUADS);
                    for (int row = 0; row < rows; row++)
                        for (int column = 0; column < columns; column++)
                        {
                            Vertex((float)column / columns, (float)row / rows, center, aspect, radius, phase, envelope, sample, source);
                            Vertex((float)(column + 1) / columns, (float)row / rows, center, aspect, radius, phase, envelope, sample, source);
                            Vertex((float)(column + 1) / columns, (float)(row + 1) / rows, center, aspect, radius, phase, envelope, sample, source);
                            Vertex((float)column / columns, (float)(row + 1) / rows, center, aspect, radius, phase, envelope, sample, source);
                        }
                    GL.End();
                }
            }
            finally
            {
                GL.PopMatrix();
                RenderTexture.active = previous;
            }
        }

        private void RestorePlayerColors(RenderTexture destination, Vector2 center,
            float aspect, float radius, float phase, float envelope)
        {
            if (hasColoredPlayers)
                Warp(playerColors, destination, center, aspect, radius, phase, envelope,
                    playerMaterial, envelope > 0f ? 7 : 1);
        }

        private void Vertex(float x, float y, Vector2 center, float aspect, float radius,
            float phase, float envelope, int sample, RenderTexture source)
        {
            Vector2 direction = new Vector2((x - center.x) * aspect, y - center.y);
            float distance = direction.magnitude;
            float band = (distance - radius) / TimeStopWave.WarpBandHalfWidth;
            float ring = TimeStopWave.BandWeight(distance, radius);
            float wave = Mathf.Sin(band * 3f - phase * 16f) * ring * envelope * 0.02f;
            Vector2 normal = direction / Mathf.Max(distance, 0.001f);
            float bulge = Mathf.Sin(phase * Mathf.PI * 2f) * ring * envelope * 0.012f;
            float twist = ring * envelope * 0.012f;
            float blur = sample / 6f * TimeStopWave.BlurSpan * ring * envelope * distance;
            float strength = TimeStopWave.DeformationStrength;
            Vector2 offset = normal * ((wave + bulge) * strength - blur);
            offset += new Vector2(-normal.y, normal.x) * (twist * strength);
            float u = Mathf.Clamp01(x + offset.x / aspect);
            float v = Mathf.Clamp01(y + offset.y);
            if (source.texelSize.y < 0f) v = 1f - v;
            GL.Color(new Color(1f, 1f, 1f, 1f / (sample + 1)));
            GL.TexCoord2(u, v);
            GL.Vertex3(x, y, 0f);
        }

        private void DrawWavefront(RenderTexture monochrome, RenderTexture destination,
            Vector2 center, float aspect, float radius, float phase, float envelope)
        {
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = destination;
            GL.PushMatrix();
            try
            {
                GL.LoadOrtho();
                // Grade the already warped scene, then clip it at the exact
                // circle used by the white rim. The color edge cannot warp away.
                if (monochrome != null)
                {
                    screenMaterial.mainTexture = monochrome;
                    screenMaterial.SetPass(0);
                    GL.Begin(GL.TRIANGLES);
                    GL.Color(Color.white);
                    for (int segment = 0; segment < 128; segment++)
                    {
                        DiskVertex(center.x, center.y, monochrome);
                        for (int edge = 0; edge < 2; edge++)
                        {
                            float angle = (segment + edge) / 128f * Mathf.PI * 2f;
                            DiskVertex(center.x + Mathf.Cos(angle) * radius / aspect,
                                center.y + Mathf.Sin(angle) * radius, monochrome);
                        }
                    }
                    GL.End();
                }
                RestorePlayerColors(destination, center, aspect, radius, phase, envelope);
                // Keep both white ripples outside color grading.
                screenMaterial.mainTexture = Texture2D.whiteTexture;
                screenMaterial.SetPass(0);
                DrawRipple(center, aspect, radius, envelope * 0.85f);
                DrawRipple(center, aspect, radius * 0.78f, envelope * 0.3f);
            }
            finally
            {
                GL.PopMatrix();
                RenderTexture.active = previous;
            }
        }

        private static void DiskVertex(float x, float y, RenderTexture source)
        {
            GL.TexCoord2(x, source.texelSize.y < 0f ? 1f - y : y);
            GL.Vertex3(x, y, 0f);
        }

        private static void DrawRipple(Vector2 center, float aspect, float radius, float alpha)
        {
            GL.Begin(GL.TRIANGLE_STRIP);
            GL.Color(new Color(1f, 1f, 1f, alpha));
            GL.TexCoord2(0.5f, 0.5f);
            for (int segment = 0; segment <= 128; segment++)
            {
                float angle = segment / 128f * Mathf.PI * 2f;
                float x = Mathf.Cos(angle) / aspect;
                float y = Mathf.Sin(angle);
                float inner = Mathf.Max(0f, radius - TimeStopWave.RimHalfWidth);
                GL.Vertex3(center.x + x * inner, center.y + y * inner, 0f);
                GL.Vertex3(center.x + x * (radius + TimeStopWave.RimHalfWidth),
                    center.y + y * (radius + TimeStopWave.RimHalfWidth), 0f);
            }
            GL.End();
        }

        private void OnGUI()
        {
            if (releaseTime >= 0f || activating) return;
            PlayerHUD hud;
            SpriteSM icon;
            if (!TryGetCasterSkillIcon(out hud, out icon)) return;
            Camera uiCamera = SortOfFollow.GetInstance() != null ?
                SortOfFollow.GetInstance().UICamera : null;
            Rect iconRect;
            if (!TryGetIconScreenRect(icon, uiCamera, out iconRect)) return;
            float fraction = Mathf.Clamp01(remaining / TimeStopState.Duration);
            float lineWidth = iconRect.width * fraction;
            if (lineWidth <= 0.5f) return;
            float gap = Mathf.Max(2f, Mathf.Round(iconRect.height * 0.2f));
            float thickness = Mathf.Max(1f, Mathf.Round(iconRect.height * 0.12f));
            float lineX = hud.direction >= 0 ? iconRect.x : iconRect.xMax - lineWidth;
            Color previous = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(Mathf.Round(lineX), Mathf.Round(iconRect.yMax + gap),
                Mathf.Max(1f, Mathf.Round(lineWidth)), thickness), Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private bool TryGetCasterSkillIcon(out PlayerHUD hud, out SpriteSM icon)
        {
            hud = null;
            icon = null;
            if (caster == null || HeroController.players == null) return false;
            foreach (Player player in HeroController.players)
            {
                if (player == null || player.character == null || player.hud == null ||
                    (player.character.transform != caster &&
                    !caster.IsChildOf(player.character.transform))) continue;
                hud = player.hud;
                if (!hud.gameObject.activeInHierarchy || hud.grenadeIcons == null) return false;
                // The last charge hides every icon; its slot still anchors the countdown.
                foreach (SpriteSM candidate in hud.grenadeIcons)
                    if (candidate != null)
                    {
                        icon = candidate;
                        return true;
                    }
                return false;
            }
            return false;
        }

        private static bool TryGetIconScreenRect(SpriteSM icon, Camera uiCamera, out Rect rect)
        {
            rect = default(Rect);
            if (uiCamera == null) return false;
            MeshFilter mesh = icon.GetComponent<MeshFilter>();
            if (mesh == null || mesh.sharedMesh == null) return false;
            // HUD sprites lie in the UI camera's XY plane. Mesh bounds include
            // the sprite anchor and BroMaker's SpecialIconOffset even when hidden.
            Bounds bounds = mesh.sharedMesh.bounds;
            Vector3 first = uiCamera.WorldToScreenPoint(icon.transform.TransformPoint(bounds.min));
            Vector3 second = uiCamera.WorldToScreenPoint(icon.transform.TransformPoint(bounds.max));
            if (first.z <= 0f || second.z <= 0f) return false;
            rect = Rect.MinMaxRect(Mathf.Min(first.x, second.x),
                Screen.height - Mathf.Max(first.y, second.y), Mathf.Max(first.x, second.x),
                Screen.height - Mathf.Min(first.y, second.y));
            return rect.width > 0f && rect.height > 0f;
        }

        private static Texture2D CreateLut(int mode)
        {
            Texture2D lut = new Texture2D(1024, 32, TextureFormat.RGB24, false, true);
            lut.name = "Jotaro-Color-" + mode;
            lut.hideFlags = HideFlags.HideAndDontSave;
            lut.wrapMode = TextureWrapMode.Clamp;
            lut.filterMode = FilterMode.Bilinear;
            Color[] colors = new Color[32768];
            for (int blue = 0; blue < 32; blue++)
                for (int green = 0; green < 32; green++)
                    for (int red = 0; red < 32; red++)
                    {
                        float r = red / 31f, g = green / 31f, b = blue / 31f;
                        float gray = 0.299f * r + 0.587f * g + 0.114f * b;
                        Color color;
                        if (mode == -1) color = new Color(r, g, b);
                        else if (mode == 1) color = new Color(1f - gray, 1f - gray, 1f - gray);
                        else if (mode == 2) color = new Color(
                            Mathf.Clamp01(r * 0.8f + gray * 0.35f + 0.08f),
                            Mathf.Clamp01(g * 0.7f + gray * 0.3f + 0.04f), b * 0.48f + gray * 0.2f);
                        else color = new Color(gray, gray, gray);
                        if (mode == 3) color *= 0.65f;
                        colors[blue * 32 + green * 1024 + red] = color;
                    }
            lut.SetPixels(colors);
            lut.Apply(false, true);
            return lut;
        }

        private void OnDestroy()
        {
            if (screenMaterial != null) Destroy(screenMaterial);
            if (colorMaterial != null) Destroy(colorMaterial);
            if (lutBlendMaterial != null) Destroy(lutBlendMaterial);
            if (playerMaterial != null) Destroy(playerMaterial);
            foreach (Material capture in playerCaptureMaterials.Values) Destroy(capture);
            playerCaptureMaterials.Clear();
            if (playerPass != null)
            {
                if (playerCamera != null)
                    playerCamera.RemoveCommandBuffer(CameraEvent.BeforeImageEffects, playerPass);
                playerPass.Release();
            }
            if (playerColors != null)
            {
                playerColors.Release();
                Destroy(playerColors);
            }
            if (normalLut != null) Destroy(normalLut);
            if (frozenLut != null) Destroy(frozenLut);
            if (invertedLut != null) Destroy(invertedLut);
            if (warmLut != null) Destroy(warmLut);
            if (darkLut != null) Destroy(darkLut);
            if (releaseAudio != null)
            {
                releaseAudio.Stop();
                Destroy(releaseAudio);
            }
        }
    }
}
