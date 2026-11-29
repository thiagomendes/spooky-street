using System;
using System.Collections.Generic;
using SpookyStreet.Core.Art;
using SpookyStreet.Core.LivingStreet;
using SpookyStreet.Core.World;
using SpookyStreet.Core.Nonverbal;
using SpookyStreet.Localization;
using SpookyStreet.UI;
using UnityEngine;
using UnityEngine.UI;
using Keys = SpookyStreet.Core.Localization.LocalizationKeys.PumpkinCarving;

namespace SpookyStreet.LivingStreet
{
    /// <summary>
    /// Nana Pearl's pumpkin carving screen (living-street §4.5): a low paper board with four face cards (the lit pumpkin's
    /// picture and its name) and a big "Let's carve!" button, so the table, Nana and Pip stay in view above it (no scrim).
    /// The chosen card stands out as on the lantern table (plum mat, a little larger, orange stitch; resting cards keep
    /// full paper). While the carving plays only the close disc stays: Back or a tap skips to her lit pumpkin. Touch first;
    /// gamepad and keyboard move a focus outline through the S004 UI base.
    /// </summary>
    public sealed class PumpkinPickerView : MonoBehaviour
    {
        public static readonly Vector2 CardSize = new Vector2(LanternPickerLayout.CardWidth, LanternPickerLayout.CardHeight);

        public const float PictureSize = 124f;

        /// <summary>The board: one row of cards and the button, low on the screen (its centre this far below the middle).</summary>
        public const float BoardHeight = 340f;
        public const float BoardOffsetY = -180f;

        private readonly Dictionary<PumpkinFace, Image> _cards = new Dictionary<PumpkinFace, Image>();
        private readonly Dictionary<PumpkinFace, Image> _mats = new Dictionary<PumpkinFace, Image>();
        private readonly Dictionary<PumpkinFace, RectTransform> _slots = new Dictionary<PumpkinFace, RectTransform>();
        private readonly Dictionary<PumpkinFace, Image> _stitches = new Dictionary<PumpkinFace, Image>();
        private readonly Dictionary<PumpkinFace, Button> _buttons = new Dictionary<PumpkinFace, Button>();
        private UiFocusScreen _nav;
        private PumpkinPicker _picker;
        private bool _carving;

        /// <summary>"Let's carve!" was pressed (the picker has the face).</summary>
        public event Action Carved;

        /// <summary>The close disc (or Back) while picking: nothing carved.</summary>
        public event Action Closed;

        /// <summary>The close disc (or Back) while the carving plays: straight to the lit pumpkin.</summary>
        public event Action Skipped;

        public bool IsOpen => gameObject.activeSelf;

        /// <summary>True while the board shows (false during the carving: only the skip disc).</summary>
        public bool Picking => IsOpen && !_carving;

        public Button CarveButton { get; private set; }

        public Button CloseButton { get; private set; }

        public RectTransform Board { get; private set; }

        public UiFocusScreen Navigation => _nav;

        public Button FaceButton(PumpkinFace face) => _buttons[face];

        public Image FaceCard(PumpkinFace face) => _cards[face];

        public Image ChosenMat(PumpkinFace face) => _mats[face];

        public RectTransform FaceSlot(PumpkinFace face) => _slots[face];

        /// <summary>The name under each face's card (tests: readable names).</summary>
        public Dictionary<PumpkinFace, Text> FaceNames { get; } = new Dictionary<PumpkinFace, Text>();

        public PumpkinFace Chosen => _picker != null ? _picker.Chosen : PumpkinCraft.Default;

        public static PumpkinPickerView Create(RectTransform canvasRoot)
        {
            var root = UiFactory.Panel(canvasRoot, "PumpkinTable", new Color(0f, 0f, 0f, 0f));
            var view = root.gameObject.AddComponent<PumpkinPickerView>();
            view.Build(root.rectTransform);
            root.gameObject.SetActive(false);
            return view;
        }

        private void Build(RectTransform root)
        {
            var content = UiFactory.Stretch(UiFactory.Rect(root, "Content"));
            content.gameObject.AddComponent<SafeAreaFitter>();
            var board = UiFactory.PaperCard(content, "Board", new Vector2(0.5f, 0.5f), new Vector2(0f, BoardOffsetY),
                new Vector2(LanternPickerLayout.BoardWidth, BoardHeight), 0.5f);
            Board = board.rectTransform;
            var rows = board.transform;
            var matTint = Palette.Hex(LanternPickerLayout.ChosenMatRgb);
            for (int i = 0; i < PumpkinCraft.Faces.Count; i++)
            {
                var face = PumpkinCraft.Faces[i];
                string id = PumpkinCraft.FaceId(face);
                float tilt = i % 2 == 0 ? 1.4f : -1.2f;
                var slot = UiFactory.Place(UiFactory.Rect(rows, "Slot_" + id), new Vector2(0.5f, 1f),
                    new Vector2(LanternPickerLayout.ColumnX(i), -30f - CardSize.y * 0.5f), CardSize);
                _slots[face] = slot;
                var mat = UiFactory.Sprite(slot, "Chosen", null, Color.white, new Vector2(0.5f, 0.5f), Vector2.zero,
                    CardSize + Vector2.one * (2f * LanternPickerLayout.ChosenMatPad));
                UiFactory.ApplySurface(mat, UiSpriteCatalog.PaperTag, Palette.WarmPaper, matTint);
                mat.rectTransform.localRotation = Quaternion.Euler(0f, 0f, tilt);
                mat.raycastTarget = false;
                UiFactory.InkShadow(mat, new Vector2(4f, -6f), 0.6f);
                mat.gameObject.SetActive(false);
                _mats[face] = mat;
                var card = UiFactory.PaperCard(slot, "Face_" + id, new Vector2(0.5f, 0.5f), Vector2.zero, CardSize, tilt);
                card.raycastTarget = true;
                var stitch = card.transform.Find("Stitch");
                _stitches[face] = stitch != null ? stitch.GetComponent<Image>() : null;
                // The lit pumpkin with that face (Blender picture); a plain orange disc if the picture is missing.
                var tile = Resources.Load<Sprite>(PumpkinCarvingArt.FaceTile(id));
                var picture = UiFactory.Sprite(card.transform, "Picture", tile != null ? tile : UiFactory.Circle,
                    tile != null ? Color.white : Palette.Hex(0xEE7F2D), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f),
                    new Vector2(PictureSize, PictureSize));
                picture.preserveAspect = true;
                picture.raycastTarget = false;
                var name = UiFactory.Label(card.transform, "Name", PumpkinCraft.FaceKey(face), LanternPickerLayout.LabelFontSize,
                    TextAnchor.MiddleCenter, UiFactory.Ink, UiFactory.BoldFont);
                name.verticalOverflow = VerticalWrapMode.Overflow;
                UiFactory.Place(name.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(LanternPickerLayout.LabelWidth, 48f));
                FaceNames[face] = name;
                var button = card.gameObject.AddComponent<Button>();
                button.targetGraphic = card;
                button.transition = Selectable.Transition.None;
                card.gameObject.AddComponent<PressScale>();
                var captured = face;
                button.onClick.AddListener(() => Choose(captured));
                _cards[face] = card;
                _buttons[face] = button;
            }

            CarveButton = UiFactory.PrimaryButton(rows, "Carve", Keys.Carve, new Vector2(0.5f, 0f), new Vector2(0f, 62f),
                new Vector2(340f, 88f), Carve);

            var disc = UiFactory.FeltDisc(content, "CloseButton", UiSpriteCatalog.FeltDiscNight, Palette.WarmPaper,
                UiSpriteCatalog.IconClose, Palette.WarmPaper, null, UiFactory.SystemDiscDiameter, Vector2.one,
                new Vector2(-LanternPickerLayout.CloseDiscInsetX, -LanternPickerLayout.CloseDiscInsetY), 1f);
            CloseButton = disc.gameObject.AddComponent<Button>();
            CloseButton.targetGraphic = disc;
            CloseButton.transition = Selectable.Transition.None;
            CloseButton.onClick.AddListener(Close);
            AccessibleName.Set(CloseButton.gameObject, Keys.Close);

            _nav = UiFocusScreen.Attach(gameObject, PumpkinCraft.FocusGraph(), content);
            _nav.Bind(PumpkinCraft.FocusClose, CloseButton);
            _nav.Bind(PumpkinCraft.FocusCarve, CarveButton);
            foreach (var pair in _buttons)
            {
                _nav.Bind(PumpkinCraft.FocusFace(pair.Key), pair.Value);
            }

            _nav.AddPrompt(ControlPrompt.Back, CloseButton.transform, new Vector2(0.5f, 0f), new Vector2(0f, -40f), 48f);
        }

        /// <summary>Opens the board on the picker's face (the session's picker: Pip's last face or the default).</summary>
        public void Open(PumpkinPicker picker)
        {
            _picker = picker;
            _carving = false;
            Board.gameObject.SetActive(true);
            gameObject.SetActive(true);
            Refresh();
            _nav.FocusOn(PumpkinCraft.FocusFace(Chosen));
        }

        /// <summary>The carving plays: the board goes, the close disc stays to skip.</summary>
        public void ShowCarving()
        {
            _carving = true;
            Board.gameObject.SetActive(false);
            gameObject.SetActive(true);
            _nav.FocusOn(PumpkinCraft.FocusClose);
        }

        public void Choose(PumpkinFace face)
        {
            if (_picker != null && _picker.Choose(face))
            {
                Refresh();
            }
        }

        private void Refresh()
        {
            foreach (var pair in _cards)
            {
                bool chosen = pair.Key == Chosen;
                pair.Value.color = Palette.Hex(LanternPickerLayout.RestingCardTintRgb);
                _slots[pair.Key].localScale = Vector3.one * (chosen ? LanternPickerLayout.ChosenScale : 1f);
                _mats[pair.Key].gameObject.SetActive(chosen);
                var stitch = _stitches[pair.Key];
                if (stitch != null)
                {
                    stitch.color = Palette.Hex(chosen ? LanternPickerLayout.ChosenStitchRgb : LanternPickerLayout.RestingStitchRgb);
                }
            }
        }

        public void Carve()
        {
            if (!Picking)
            {
                return;
            }

            Carved?.Invoke();
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            if (_carving)
            {
                Skipped?.Invoke();
                return;
            }

            gameObject.SetActive(false);
            Closed?.Invoke();
        }

        /// <summary>Hides without raising events (the end of the carving, back to title, a reset).</summary>
        public void Cancel()
        {
            _carving = false;
            gameObject.SetActive(false);
        }
    }
}
