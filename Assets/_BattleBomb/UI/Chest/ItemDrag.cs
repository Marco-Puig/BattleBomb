using System;
using BattleBomb.Gameplay.Data;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BattleBomb.UI.Chest
{
    /// <summary>Lets a cell's item be dragged by a mouse or a finger. The item follows the pointer, the place that will take it lights up,
    /// and one that is not taken springs back.</summary>
    internal sealed class ItemDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private const float HomeSeconds = 0.15f;

        /// <summary>What is lifted and the place to light for it, if any will take it, or null when there is nothing to lift.</summary>
        internal Func<(ItemPicture Picture, RectTransform Place)?> Lift;

        /// <summary>Lets go of it here. True when it was taken.</summary>
        internal Func<PointerEventData, bool> Drop;

        private Image _held;
        private Image _lit;
        private Vector3 _from;
        private float _home = -1f;

        public void OnBeginDrag(PointerEventData turn)
        {
            PutAway();
            if (turn.button != PointerEventData.InputButton.Left || !(Lift() is var (picture, place)))
            {
                turn.pointerDrag = null;
                return;
            }

            // A drag that ends where it began is not a click.
            turn.eligibleForClick = false;
            _held = UiBuild.Box("Dragged", GetComponentInParent<Canvas>().transform, Color.white);
            _held.rectTransform.anchorMin = _held.rectTransform.anchorMax = Vector2.one * 0.5f;
            _held.rectTransform.sizeDelta = ((RectTransform)transform).rect.size;
            _held.preserveAspect = true;
            _held.Draw(picture);
            _held.sprite = picture.Drawing != null ? picture.Drawing : UiBuild.Hatch;
            if (place != null)
            {
                _lit = UiBuild.Box("Lit", place, new Color(UiBuild.Gold.r, UiBuild.Gold.g, UiBuild.Gold.b, 0.12f));
            }

            OnDrag(turn);
        }

        public void OnDrag(PointerEventData turn)
        {
            if (_held != null && RectTransformUtility.ScreenPointToWorldPointInRectangle(
                (RectTransform)_held.transform.parent, turn.position, turn.pressEventCamera, out Vector3 at))
            {
                _held.transform.position = at;
            }
        }

        public void OnEndDrag(PointerEventData turn)
        {
            if (_held == null)
            {
                return;
            }

            if (Drop(turn))
            {
                PutAway();
                return;
            }

            if (_lit != null)
            {
                Destroy(_lit.gameObject);
            }

            _from = _held.transform.position;
            _home = 0f;
        }

        private void Update()
        {
            if (_home < 0f)
            {
                return;
            }

            _home += Time.unscaledDeltaTime / HomeSeconds;
            _held.transform.position = Vector3.Lerp(_from, transform.position, Mathf.SmoothStep(0f, 1f, _home));
            if (_home >= 1f)
            {
                PutAway();
            }
        }

        private void OnDisable() => PutAway();

        private void PutAway()
        {
            _home = -1f;
            foreach (Image each in new[] { _held, _lit })
            {
                if (each != null)
                {
                    Destroy(each.gameObject);
                }
            }

            _held = _lit = null;
        }
    }
}
