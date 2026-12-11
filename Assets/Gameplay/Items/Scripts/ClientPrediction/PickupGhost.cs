using System;
using UnityEngine;

namespace Gameplay.Items
{
    public class PickupGhost : MonoBehaviour
    {
        private const float Timeout = 1.5f;       // sécurité si aucune réponse
        private const float ConfirmGrace = 0.5f;  // attente du vrai item après confirmation

        private float _age;
        private float _confirmedAt = -1f;
        private Action _onRollback;

        public static PickupGhost Create(SO_Item data, Transform hand, Action onRollback)
        {
            var go = new GameObject($"Ghost_{data.ItemName}");
            go.transform.SetParent(hand, false);

            PickupGhost ghost = go.AddComponent<PickupGhost>();
            ghost._onRollback = onRollback;

            GameObject visual = Instantiate(data.VisualPrefabLocal, go.transform);
            visual.transform.localPosition = data.OffsetInHand;

            SetLayerRecursively(go, LayerMask.NameToLayer("ItemInHand"));
            return ghost;
        }

        public void Confirm() => _confirmedAt = Time.time;

        // Le vrai item est arrivé : on supprime sans rollback
        public void Dismiss()
        {
            _onRollback = null;
            Destroy(gameObject);
        }

        // Refus / timeout : on restaure le monde
        public void Rollback()
        {
            Action cb = _onRollback;
            _onRollback = null;
            cb?.Invoke();
            Destroy(gameObject);
        }

        private void Update()
        {
            _age += Time.deltaTime;

            if (_confirmedAt >= 0f)
            {
                if (Time.time - _confirmedAt > ConfirmGrace) Dismiss();
                return;
            }

            if (_age > Timeout) Rollback();
        }

        private static void SetLayerRecursively(GameObject g, int layer)
        {
            g.layer = layer;
            foreach (Transform child in g.transform)
                SetLayerRecursively(child.gameObject, layer);
        }
    }
}