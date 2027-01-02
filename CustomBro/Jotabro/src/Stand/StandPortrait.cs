using BroMakerLib;
using UnityEngine;

namespace JotabroMod
{
    internal sealed class StandPortrait : MonoBehaviour
    {
        private Jotabro owner;
        private Material material;
        private bool visible;
        private bool attacking;
        private PlayerHUD hud;
        private Material originalMaterial;
        private Vector2 displaySize;
        private Vector3 originalLivesPosition;
        private Vector3 originalNamePosition;
        private Vector3 originalFuelPosition;
        private Vector3[] originalIconPositions;

        internal void Initialize(Jotabro character)
        {
            owner = character;
            material = ResourcesController.GetMaterial(owner.Info.path, "stand-avatar.png");
            material.mainTexture.filterMode = FilterMode.Point;
            material.mainTexture.wrapMode = TextureWrapMode.Clamp;
        }

        internal void Refresh(bool visible, bool attacking)
        {
            this.visible = visible;
            this.attacking = attacking;
        }

        private void LateUpdate()
        {
            // Helicopter entry disables the hero script before Start. The HUD
            // must bind independently, after native avatar setup has finished.
            if (owner.playerNum < 0 || owner.playerNum >= HeroController.players.Length) return;
            Player player = HeroController.players[owner.playerNum];
            if (player == null || player.character != owner) { Release(); return; }
            PlayerHUD target = player.hud;
            if (target == null || target.avatar == null || target.secondAvatar == null) return;
            if (hud != target)
            {
                Release();
                hud = target;
                originalMaterial = hud.secondAvatar.GetComponent<Renderer>().sharedMaterial;
                originalLivesPosition = hud.livesText.transform.localPosition;
                originalNamePosition = hud.nameText.transform.localPosition;
                originalFuelPosition = hud.fuelSprite.transform.localPosition;
                originalIconPositions = new Vector3[hud.grenadeIcons.Length];
                for (int i = 0; i < hud.grenadeIcons.Length; i++)
                    originalIconPositions[i] = hud.grenadeIcons[i].transform.localPosition;
            }
            SpriteSM portrait = hud.secondAvatar;
            if (!portrait.gameObject.activeSelf || portrait.GetComponent<Renderer>().sharedMaterial != material)
            {
                // Initialize native mirrored sizes and the base icon layout.
                hud.GoToDoubleAvatarMode(hud.avatar.GetComponent<Renderer>().sharedMaterial, material);
                displaySize = new Vector2(portrait.width, portrait.height);
                portrait.RecalcTexture();
                portrait.SetPixelDimensions(new Vector2(32f, 64f));
                portrait.CalcUVs();
                portrait.UpdateUVs();
                // Atlas changes can auto-resize the sprite and lose its mirrored
                // width. Preserve the size chosen by the native Boondock layout.
                portrait.SetSize(displaySize.x, displaySize.y);
                portrait.SetColor(Color.white);
            }
            // The main avatar can belong to UICamera while the stand belongs
            // to PlayerHUD. Convert the HUD-scaled offset to world coordinates.
            portrait.transform.position = hud.avatar.transform.position +
                hud.transform.TransformVector(new Vector3(hud.direction * 24f, -2f, 4f));
            // Keep both labels outside the stand's full width, with a small
            // gap. Assign X directly so repeated frames cannot add drift.
            float portraitX = hud.transform.InverseTransformPoint(portrait.transform.position).x;
            float textX = portraitX + hud.direction * (Mathf.Abs(displaySize.x) * 0.5f + 2f);
            Vector3 livesPosition = hud.livesText.transform.localPosition;
            livesPosition.x = textX;
            hud.livesText.transform.localPosition = livesPosition;
            AlignSpecialIcons();
            Vector3 namePosition = hud.nameText.transform.localPosition;
            namePosition.x = textX;
            hud.nameText.transform.localPosition = namePosition;
            // The native fuel gauge keeps the single-avatar origin. Align it
            // with the labels beyond both portraits, in its own parent's space.
            Vector3 fuelPosition = hud.fuelSprite.transform.position;
            fuelPosition.x = hud.transform.TransformPoint(new Vector3(textX, 0f, 0f)).x;
            hud.fuelSprite.transform.position = fuelPosition;
            // Dark frames have identical alpha and RGB at 20% of the original.
            // Selecting the texture row avoids shader-specific tint/flash behavior.
            // SpriteSM measures pixel Y from the top of the texture, then
            // converts it to the lower-left UV. The top row ends at Y=64.
            Vector2 pixel = new Vector2(attacking ? 32f : 0f, visible ? 64f : 128f);
            if (portrait.lowerLeftPixel != pixel)
            {
                portrait.SetLowerLeftPixel(pixel);
                portrait.SetSize(displaySize.x, displaySize.y);
            }
        }

        private void AlignSpecialIcons()
        {
            // Include BroMaker's mesh offset and the icon's actual anchor/scale.
            // Local mesh bounds remain usable when zero ammo hides every icon.
            SpriteSM first = hud.grenadeIcons[0];
            Bounds bounds = first.GetComponent<MeshFilter>().sharedMesh.bounds;
            float a = first.transform.TransformPoint(new Vector3(bounds.min.x, 0f, 0f)).x;
            float b = first.transform.TransformPoint(new Vector3(bounds.max.x, 0f, 0f)).x;
            float edge = hud.direction > 0 ? Mathf.Min(a, b) : Mathf.Max(a, b);
            float shift = hud.livesText.transform.position.x - edge;
            foreach (SpriteSM icon in hud.grenadeIcons)
            {
                Vector3 position = icon.transform.position;
                position.x += shift;
                icon.transform.position = position;
            }
        }

        internal void Release()
        {
            if (hud != null && hud.secondAvatar != null)
            {
                SpriteSM portrait = hud.secondAvatar;
                Renderer renderer = portrait.GetComponent<Renderer>();
                // An old character must not clear a replacement bro's second portrait.
                if (renderer.sharedMaterial == material)
                {
                    portrait.gameObject.SetActive(false);
                    renderer.sharedMaterial = originalMaterial;
                    portrait.RecalcTexture();
                    portrait.SetLowerLeftPixel(new Vector2(0f, 64f));
                    hud.livesText.transform.localPosition = originalLivesPosition;
                    hud.nameText.transform.localPosition = originalNamePosition;
                    hud.fuelSprite.transform.localPosition = originalFuelPosition;
                    for (int i = 0; i < hud.grenadeIcons.Length; i++)
                        hud.grenadeIcons[i].transform.localPosition = originalIconPositions[i];
                }
            }
            hud = null;
            originalMaterial = null;
            originalIconPositions = null;
        }

        private void OnDestroy() { Release(); }
    }
}
