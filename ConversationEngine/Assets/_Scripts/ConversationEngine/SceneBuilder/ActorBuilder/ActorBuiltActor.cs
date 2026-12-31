using System.Collections.Generic;
using System.Collections.Generic;
using System.Linq;
using System;
using UnityEngine;
namespace ConversationEngine.SceneBuilder.ActorBuilder
{
    public class ActorBuiltActor : MonoBehaviour
    {
        #region Runtime Data
        [SerializeField] private List<ActorBuiltBodyPart> bodyParts = new List<ActorBuiltBodyPart>();
        [SerializeField] private List<Animator> animationControllers = new List<Animator>();
        private readonly Dictionary<int, ActorBuiltBodyPart> bodyPartById = new Dictionary<int, ActorBuiltBodyPart>();
        private readonly Dictionary<int, ActorBuiltPivotPoint> pivotById = new Dictionary<int, ActorBuiltPivotPoint>();
        #endregion

        #region Unity Methods
        private void Awake()
        {
            CacheAnimationControllers();
        }
        #endregion

        #region Setup
        public void RegisterBodyPart(ActorBuiltBodyPart bodyPart)
        {
            if (bodyPart == null) return;
            if (bodyParts.Any(x => x == bodyPart)) return;
            bodyParts.Add(bodyPart);
            bodyPartById[bodyPart.BodyPartId] = bodyPart;
            RegisterBodyPartPivots(bodyPart);
        }
        public void RebuildCache()
        {
            bodyPartById.Clear();
            pivotById.Clear();
            for (int i = 0; i < bodyParts.Count; i++)
            {
                ActorBuiltBodyPart bodyPart = bodyParts[i];
                if (bodyPart == null) continue;
                bodyPartById[bodyPart.BodyPartId] = bodyPart;
                RegisterBodyPartPivots(bodyPart);
            }
        }
        private void RegisterBodyPartPivots(ActorBuiltBodyPart bodyPart)
        {
            List<ActorBuiltPivotPoint> pivots = bodyPart.GetPivots();
            for (int i = 0; i < pivots.Count; i++)
            {
                ActorBuiltPivotPoint pivot = pivots[i];
                if (pivot == null) continue;
                if (pivotById.ContainsKey(pivot.PivotId)) continue;
                pivotById[pivot.PivotId] = pivot;
            }
        }
        #endregion

        #region Animation Flow
        public void CacheAnimationControllers()
        {
            animationControllers = GetComponentsInChildren<Animator>(true).Where(x => x != null && x.runtimeAnimatorController != null).ToList();
        }
        public void SetIsTalking(bool isTalking)
        {
            if (animationControllers == null || animationControllers.Count == 0 || animationControllers.Any(x => x == null)) CacheAnimationControllers();
            List<Animator> activeControllers = animationControllers.Where(x => x != null && x.gameObject.activeInHierarchy).ToList();
            for (int i = 0; i < activeControllers.Count; i++)
            {
                Animator animator = activeControllers[i];
                if (!animator.parameters.Any(x => x.type == AnimatorControllerParameterType.Bool && x.name == "IsTalking")) continue;
                animator.SetBool("IsTalking", isTalking);
            }
        }
        #endregion

        #region Access
        public Transform GetAttachTarget(int pivotId)
        {
            switch (pivotId)
            {
                case 0:
                    return transform;
                default:
                    if (pivotById.TryGetValue(pivotId, out ActorBuiltPivotPoint pivotPoint) && pivotPoint != null) return pivotPoint.transform;
                    return transform;
            }
        }
        public Transform GetPivotTransform(int pivotId)
        {
            if (pivotId <= 0) return null;
            if (!pivotById.TryGetValue(pivotId, out ActorBuiltPivotPoint pivotPoint)) return null;
            if (pivotPoint == null) return null;
            return pivotPoint.transform;
        }
        public bool SetBodyPartResource(int bodyPartId, string resourceId)
        {
            if (!bodyPartById.TryGetValue(bodyPartId, out ActorBuiltBodyPart bodyPart) || bodyPart == null) return false;
            bodyPart.SetCurrentResource(resourceId);
            return true;
        }
        public bool SetBodyPartResource(string bodyPartName, string resourceId)
        {
            if (string.IsNullOrWhiteSpace(bodyPartName)) return false;
            ActorBuiltBodyPart bodyPart = bodyParts.FirstOrDefault(x => x != null && string.Equals(x.BodyPartName, bodyPartName, StringComparison.OrdinalIgnoreCase));
            if (bodyPart == null) return false;
            bodyPart.SetCurrentResource(resourceId);
            return true;
        }
        public bool SetBodyPartVisible(int bodyPartId, bool visible)
        {
            if (!bodyPartById.TryGetValue(bodyPartId, out ActorBuiltBodyPart bodyPart) || bodyPart == null) return false;
            bodyPart.SetBodyPartVisible(visible);
            return true;
        }
        public bool SetBodyPartVisible(string bodyPartName, bool visible)
        {
            if (string.IsNullOrWhiteSpace(bodyPartName)) return false;
            ActorBuiltBodyPart bodyPart = bodyParts.FirstOrDefault(x => x != null && string.Equals(x.BodyPartName, bodyPartName, StringComparison.OrdinalIgnoreCase));
            if (bodyPart == null) return false;
            bodyPart.SetBodyPartVisible(visible);
            return true;
        }
        #endregion
    }
}
