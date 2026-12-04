using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace JotabroMod
{
    // Combine the time-stop color stages with Nebro's native distortion ring.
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
        private SpriteSM nativeDistortion;
        private Renderer nativeDistortionRenderer;
        private float nativeDistortionAlpha;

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
            visual.screenMaterial = CreateMaterial("Sprites/Default");
            // A camera image is RGB content, not a sprite opacity mask. Force
            // opaque texture alpha so framebuffer alpha cannot hide the warp.
            visual.screenMaterial.EnableKeyword("ETC1_EXTERNAL_ALPHA");
            visual.screenMaterial.SetTexture("_AlphaTex", Texture2D.whiteTexture);
            visual.screenMaterial.SetFloat("_EnableExternalAlpha", 1f);
            string suffix = QualitySettings.activeColorSpace == ColorSpace.Linear ? "Linear" : string.Empty;
            visual.colorMaterial = CreateMaterial("Hidden/Amplify Color/Base" + suffix);
            visual.colorMaterial.EnableKeyword("AC_QUALITY_STANDARD");
            visual.lutBlendMaterial = CreateMaterial("Hidden/Amplify Color/BlendCache");
            visual.playerMaterial = CreateMaterial("Sprites/Default");
            visual.playerPass = new CommandBuffer();
            visual.playerPass.name = "Jotabro active player colors";
            // Capture heroes while the ground scene depth still exists. The
            // effects camera clears depth and only renders the effects layer.
            visual.playerCamera.AddCommandBuffer(CameraEvent.BeforeImageEffects, visual.playerPass);
            visual.normalLut = CreateLut(-1);
            visual.frozenLut = CreateLut(0);
            visual.invertedLut = CreateLut(1);
            visual.warmLut = CreateLut(2);
            visual.darkLut = CreateLut(3);
            // Own a separate instance, outside the effect pool. Its size and
            // opacity follow our cast/recovery clock while world effects freeze.
            DistortionGrow distortion = Instantiate(EffectsController.instance.distortionWobbleGrowPrefab,
                position, Quaternion.identity);
            distortion.name = "Jotabro native time-stop distortion";
            distortion.enabled = false;
            visual.nativeDistortion = distortion.GetComponent<SpriteSM>();
            visual.nativeDistortionRenderer = distortion.GetComponent<Renderer>();
            visual.nativeDistortionAlpha = distortion.alphaM;
            // The controller is destroyed as soon as the world resumes. Own
            // this source on the visual so the complete outro remains audible.
            visual.releaseAudio = JotabroAudio.Create(camera.gameObject, true);
            visual.releaseAudio.volume = 1f;
            visual.releaseAudio.pitch = 1f;
            visual.BeginCast(position, duration, endClip, releaseSpeed, actor);
            return visual;
        }

        private static Material CreateMaterial(string shader)
        {
            return new Material(Shader.Find(shader)) { hideFlags = HideFlags.HideAndDontSave };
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

        internal void Release(AudioClip clip)
        {
            // Manual and natural endings share the same recovery animation.
            // Only the manual ending substitutes the requested voice clip.
            releaseClip = clip;
            Release();
        }

        private void Update()
        {
            bool paused = PauseController.pauseStatus != PauseStatus.UnPaused || Time.timeScale <= 0f;
            if (releaseTime >= 0f && paused != releaseAudioPaused)
            {
                releaseAudioPaused = paused;
                JotabroAudio.SetPaused(releaseAudio, paused);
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
            UpdateNativeDistortion();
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
                RestorePlayerColors(destination);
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
            RenderTexture monochrome = null;
            try
            {
                if (releasing)
                {
                    // Restore color only outside the shrinking white rim. Keep
                    // the unswept disk monochrome, including its brief dimming.
                    Graphics.Blit(source, destination);
                    monochrome = RenderTexture.GetTemporary(source.width, source.height, 0, source.format);
                    Grade(source, monochrome, phase < 0.2f ? frozenLut : darkLut,
                        phase < 0.2f ? darkLut : frozenLut, phase < 0.2f ?
                        Mathf.SmoothStep(0f, 1f, phase / 0.2f) :
                        Mathf.SmoothStep(0f, 1f, (phase - 0.2f) / 0.8f));
                }
                else if (phase < TimeStopWave.ChargeEnd)
                    Grade(source, destination, normalLut, warmLut,
                        Mathf.SmoothStep(0f, 1f, phase / 0.15f));
                else if (radius - TimeStopWave.RimHalfWidth >= farCorner.magnitude)
                    Grade(source, destination, invertedLut, frozenLut,
                        TimeStopWave.FrozenBlend(phase, farCorner.magnitude));
                else
                {
                    Grade(source, destination, warmLut, warmLut, 0f);
                    monochrome = RenderTexture.GetTemporary(source.width, source.height, 0, source.format);
                    Grade(source, monochrome, invertedLut, invertedLut, 0f);
                }
                if (releasing || phase >= TimeStopWave.ChargeEnd)
                    DrawWavefront(monochrome, destination, center, aspect, radius, envelope);
            }
            finally
            {
                if (monochrome != null) RenderTexture.ReleaseTemporary(monochrome);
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

        private void UpdateNativeDistortion()
        {
            bool releasing = releaseTime >= 0f;
            float phase = releasing ? Mathf.Clamp01(releaseTime / releaseDuration) :
                (activationDuration > 0f ? Mathf.Clamp01(elapsed / activationDuration) : 1f);
            nativeDistortionRenderer.enabled = (releasing || activating) && phase > 0f && phase < 1f &&
                (releasing || phase >= TimeStopWave.ChargeEnd);
            if (!nativeDistortionRenderer.enabled) return;
            Vector3 viewport = effectCamera.WorldToViewportPoint(origin);
            Vector2 farCorner = new Vector2(Mathf.Max(viewport.x, 1f - viewport.x) * effectCamera.aspect,
                Mathf.Max(viewport.y, 1f - viewport.y));
            float radius = releasing ? TimeStopWave.RecoveryRadius(phase, farCorner.magnitude) :
                TimeStopWave.Radius(TimeStopWave.Expansion(phase), farCorner.magnitude);
            float diameter = radius * effectCamera.orthographicSize * 4f;
            nativeDistortion.transform.position = new Vector3(origin.x, origin.y, 0f);
            nativeDistortion.SetSize(diameter, diameter);
            nativeDistortion.SetColor(new Color(1f, 1f, 1f, Mathf.Sin(phase * Mathf.PI) * nativeDistortionAlpha));
        }

        private void RestorePlayerColors(RenderTexture destination)
        {
            if (!hasColoredPlayers) return;
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = destination;
            GL.PushMatrix();
            try
            {
                GL.LoadOrtho();
                playerMaterial.mainTexture = playerColors;
                playerMaterial.SetPass(0);
                GL.Begin(GL.QUADS);
                GL.Color(Color.white);
                DiskVertex(0f, 0f, playerColors);
                DiskVertex(1f, 0f, playerColors);
                DiskVertex(1f, 1f, playerColors);
                DiskVertex(0f, 1f, playerColors);
                GL.End();
            }
            finally
            {
                GL.PopMatrix();
                RenderTexture.active = previous;
            }
        }

        private void DrawWavefront(RenderTexture monochrome, RenderTexture destination,
            Vector2 center, float aspect, float radius, float envelope)
        {
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = destination;
            GL.PushMatrix();
            try
            {
                GL.LoadOrtho();
                // Clip the color transition at the white rim. The game's
                // distortion camera handles the native ring separately.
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
                RestorePlayerColors(destination);
                // Keep both white ripples outside color grading.
                screenMaterial.mainTexture = Texture2D.whiteTexture;
                screenMaterial.SetPass(0);
                DrawRipple(center, aspect, radius, envelope * 0.85f);
                DrawRipple(center, aspect, radius * TimeStopWave.SecondaryRadiusScale, envelope * 0.3f);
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
            lut.name = "Jotabro-Color-" + mode;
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
            if (nativeDistortion != null) Destroy(nativeDistortion.gameObject);
            foreach (Material material in new Material[] { screenMaterial, colorMaterial, lutBlendMaterial, playerMaterial })
                if (material != null) Destroy(material);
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
            foreach (Texture2D lut in new Texture2D[] { normalLut, frozenLut, invertedLut, warmLut, darkLut })
                if (lut != null) Destroy(lut);
            if (releaseAudio != null)
            {
                releaseAudio.Stop();
                Destroy(releaseAudio);
            }
        }
    }
}
