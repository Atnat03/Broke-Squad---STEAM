using System;
using System.Collections;
using UnityEngine;

namespace Gameplay.Items
{
    [Serializable]
    public class PaintingModule : ActionModule, IFirstAction
    {   
        private string _keyEvent = "PAINTING_EVENT";
        
        [SerializeField] private Material paintMat; 
        [SerializeField] private Color inkColor = Color.magenta;
        [SerializeField] private float radius = 0.5f;
        [SerializeField] private float hardness = 0.6f;
        [SerializeField] private float maxDistance = 50f;
        [SerializeField] private float _stepPainting = 0.1f;
        
        public override string Emoji => "🖌️";
        
        public ICondition Condition => ConditionParent;
        
        Coroutine _paintingCoroutine;

        public void StartFirstAction()
        {
            StopTheCoroutine();

            _paintingCoroutine = Context.Inventory.StartCoroutine(PaintingCoroutine());
        }

        public void StopFirstAction()
        {
            StopTheCoroutine();
        }

        IEnumerator PaintingCoroutine()
        {
            while (true)
            {
                Ray ray = Context.Camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));

                if (Physics.Raycast(ray, out RaycastHit hit, maxDistance))
                {
                    Paintable paintable = hit.collider.GetComponent<Paintable>();
                    if (paintable != null)
                    {
                        paintable.Paint(paintMat, hit.point, radius, hardness, inkColor);
                    }
                }
                
                
                yield return new WaitForSeconds(_stepPainting);
            }
        }

        public void OnNotInHand()
        {
            StopTheCoroutine();
        }

        public void OnThrow()
        {
            StopTheCoroutine();
        }
        
        private void StopTheCoroutine()
        {
            if (_paintingCoroutine != null)
            {
                Context.Inventory.StopCoroutine(_paintingCoroutine);
            }
        }
    }
}