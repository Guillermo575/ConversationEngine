using ConversationEngine.SceneBuilder.ActorBuilder;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace ConversationEngine.SceneBuilder
{
    public class ActorManager : MonoBehaviour
    {
        #region Public Variables
        public ActorData[] actorData;
        public bool AutomaticDistribution = true;
        public bool RealtimeLayoutPreview = true;
        public float VerticalPositionY = 0.0f;
        public int MaxActorsInScene = 3;
        public float DefaultTransitionDuration = 0.35f;
        public float TransitionOffset = 180.0f;
        [Range(0.1f, 1f)] public float HorizontalUsagePercent = 0.5f;
        #endregion

        #region Private Variables
        private readonly List<ActorData> VisibleActors = new List<ActorData>();
        private readonly Dictionary<string, int> LastSpokenOrderByActorId = new Dictionary<string, int>();
        private readonly Dictionary<int, Coroutine> ActiveTransitionByInstance = new Dictionary<int, Coroutine>();
        private readonly HashSet<string> NoMouthMovementActorIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private int SpokenOrderCounter = 0;
        #endregion

        #region General Methods
        public ActorData FindActorById(string actorId)
        {
            if (string.IsNullOrWhiteSpace(actorId)) return null;
            ActorData[] actors = actorData ?? Array.Empty<ActorData>();
            return actors.FirstOrDefault(x => x != null && string.Equals(x.Id, actorId, StringComparison.OrdinalIgnoreCase));
        }
        private bool IsActorVisible(ActorData actor)
        {
            if (actor == null || actor.gameObject == null) return false;
            return VisibleActors.Contains(actor) && actor.gameObject.activeSelf;
        }
        private int GetActorSpokenOrder(ActorData actor)
        {
            if (actor == null || string.IsNullOrWhiteSpace(actor.Id)) return int.MinValue;
            if (!LastSpokenOrderByActorId.ContainsKey(actor.Id)) return int.MinValue;
            return LastSpokenOrderByActorId[actor.Id];
        }
        private void RegisterActorSpeech(ActorData actor)
        {
            if (actor == null || string.IsNullOrWhiteSpace(actor.Id)) return;
            SpokenOrderCounter++;
            LastSpokenOrderByActorId[actor.Id] = SpokenOrderCounter;
        }
        private Vector2 GetPivotPositionByIndex(int index, int total)
        {
            if (total <= 0) return new Vector2(0f, VerticalPositionY);
            if (total == 1) return new Vector2(0f, VerticalPositionY);
            float width = GetCanvasWidth();
            float usableWidth = width * Mathf.Clamp(HorizontalUsagePercent, 0.1f, 1f);
            float step = usableWidth / (total - 1);
            float startX = -usableWidth * 0.5f;
            float posX = startX + step * index;
            return new Vector2(posX, VerticalPositionY);
        }
        private float GetCanvasWidth()
        {
            Canvas parentCanvas = GetComponentInParent<Canvas>();
            if (parentCanvas != null)
            {
                RectTransform canvasRect = parentCanvas.transform as RectTransform;
                if (canvasRect != null && canvasRect.rect.width > 0f) return canvasRect.rect.width;
            }
            return 1920f;
        }
        private Vector2 DirectionToOffset(string direction)
        {
            string normalizedDirection = string.IsNullOrWhiteSpace(direction) ? "Right" : direction.Trim().ToLower();
            switch (normalizedDirection)
            {
                case "left": return new Vector2(-TransitionOffset, 0f);
                case "up": return new Vector2(0f, TransitionOffset);
                case "down": return new Vector2(0f, -TransitionOffset);
                default: return new Vector2(TransitionOffset, 0f);
            }
        }
        private RectTransform GetActorRect(ActorData actor)
        {
            if (actor == null) return null;
            return actor.transform as RectTransform;
        }
        private CanvasGroup GetActorCanvasGroup(ActorData actor)
        {
            if (actor == null || actor.gameObject == null) return null;
            CanvasGroup canvasGroup = actor.GetComponent<CanvasGroup>();
            if (canvasGroup == null) canvasGroup = actor.gameObject.AddComponent<CanvasGroup>();
            return canvasGroup;
        }
        private void StopActorTransition(ActorData actor)
        {
            if (actor == null) return;
            int instanceId = actor.GetInstanceID();
            if (!ActiveTransitionByInstance.ContainsKey(instanceId)) return;
            Coroutine activeCoroutine = ActiveTransitionByInstance[instanceId];
            if (activeCoroutine != null) StopCoroutine(activeCoroutine);
            ActiveTransitionByInstance.Remove(instanceId);
        }
        private void RunActorTransition(ActorData actor, IEnumerator routine)
        {
            if (actor == null || routine == null) return;
            StopActorTransition(actor);
            Coroutine newCoroutine = StartCoroutine(routine);
            ActiveTransitionByInstance[actor.GetInstanceID()] = newCoroutine;
        }
        private Vector2 GetCurrentPosition(ActorData actor)
        {
            RectTransform actorRect = GetActorRect(actor);
            if (actorRect != null) return actorRect.anchoredPosition;
            Vector3 localPosition = actor.transform.localPosition;
            return new Vector2(localPosition.x, localPosition.y);
        }
        private void SetCurrentPosition(ActorData actor, Vector2 position)
        {
            RectTransform actorRect = GetActorRect(actor);
            if (actorRect != null)
            {
                actorRect.anchoredPosition = position;
                return;
            }
            actor.transform.localPosition = new Vector3(position.x, position.y, actor.transform.localPosition.z);
        }
        private void SetActorAlpha(ActorData actor, float alpha)
        {
            CanvasGroup canvasGroup = GetActorCanvasGroup(actor);
            if (canvasGroup == null) return;
            canvasGroup.alpha = Mathf.Clamp01(alpha);
        }
        private IEnumerator TransitionActor(ActorData actor, Vector2 targetPosition, float targetAlpha, float duration, bool hideAtEnd)
        {
            if (actor == null || actor.gameObject == null) yield break;
            float safeDuration = duration <= 0f ? 0.0001f : duration;
            Vector2 startPosition = GetCurrentPosition(actor);
            CanvasGroup actorCanvasGroup = GetActorCanvasGroup(actor);
            float startAlpha = actorCanvasGroup == null ? 1f : actorCanvasGroup.alpha;
            float elapsed = 0f;
            while (elapsed < safeDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / safeDuration);
                SetCurrentPosition(actor, Vector2.Lerp(startPosition, targetPosition, t));
                SetActorAlpha(actor, Mathf.Lerp(startAlpha, targetAlpha, t));
                yield return null;
            }
            SetCurrentPosition(actor, targetPosition);
            SetActorAlpha(actor, targetAlpha);
            if (hideAtEnd) actor.gameObject.SetActive(false);
            ActiveTransitionByInstance.Remove(actor.GetInstanceID());
        }
        private void EnsureActorShown(ActorData actor, Vector2 targetPosition, string direction, float duration)
        {
            if (actor == null || actor.gameObject == null) return;
            Vector2 startOffset = DirectionToOffset(direction);
            bool wasActive = actor.gameObject.activeSelf;
            if (!Application.isPlaying)
            {
                if (!wasActive) actor.gameObject.SetActive(true);
                SetCurrentPosition(actor, targetPosition);
                SetActorAlpha(actor, 1f);
                return;
            }
            if (!wasActive)
            {
                actor.gameObject.SetActive(true);
                SetCurrentPosition(actor, targetPosition + startOffset);
                SetActorAlpha(actor, 0f);
            }
            RunActorTransition(actor, TransitionActor(actor, targetPosition, 1f, duration, false));
        }
        private void EnsureActorHidden(ActorData actor, string direction, float duration)
        {
            if (actor == null || actor.gameObject == null || !actor.gameObject.activeSelf) return;
            if (!Application.isPlaying)
            {
                SetActorAlpha(actor, 0f);
                actor.gameObject.SetActive(false);
                return;
            }
            Vector2 offset = DirectionToOffset(direction);
            Vector2 current = GetCurrentPosition(actor);
            Vector2 target = current + offset;
            RunActorTransition(actor, TransitionActor(actor, target, 0f, duration, true));
        }
        private void SyncVisibleActorsFromScene()
        {
            VisibleActors.Clear();
            ActorData[] actors = actorData ?? Array.Empty<ActorData>();
            for (int i = 0; i < actors.Length; i++)
            {
                ActorData actor = actors[i];
                if (actor == null || actor.gameObject == null || !actor.gameObject.activeSelf) continue;
                VisibleActors.Add(actor);
            }
        }
        private void RefreshVisibleActorsState()
        {
            VisibleActors.RemoveAll(x => x == null || x.gameObject == null);
        }
        private ActorData ResolveLeastRecentlySpokenVisibleActor()
        {
            RefreshVisibleActorsState();
            if (VisibleActors.Count == 0) return null;
            return VisibleActors.OrderBy(x => GetActorSpokenOrder(x)).FirstOrDefault();
        }
        private void RepositionVisibleActors(float duration)
        {
            RefreshVisibleActorsState();
            for (int i = 0; i < VisibleActors.Count; i++)
            {
                ActorData actor = VisibleActors[i];
                if (actor == null || actor.gameObject == null) continue;
                Vector2 targetPosition = GetPivotPositionByIndex(i, VisibleActors.Count);
                EnsureActorShown(actor, targetPosition, "Right", duration);
            }
        }
        private void AutoPlaceActorForSpeech(ActorData actor, string showDirection, string hideDirection, float duration)
        {
            if (actor == null) return;
            RefreshVisibleActorsState();
            if (!IsActorVisible(actor))
            {
                if (MaxActorsInScene < 1) MaxActorsInScene = 1;
                if (VisibleActors.Count >= MaxActorsInScene)
                {
                    ActorData actorToHide = ResolveLeastRecentlySpokenVisibleActor();
                    if (actorToHide != null)
                    {
                        int hideIndex = VisibleActors.IndexOf(actorToHide);
                        if (hideIndex < 0) hideIndex = 0;
                        VisibleActors.Remove(actorToHide);
                        EnsureActorHidden(actorToHide, hideDirection, duration);
                        if (hideIndex > VisibleActors.Count) hideIndex = VisibleActors.Count;
                        VisibleActors.Insert(hideIndex, actor);
                    }
                    else
                    {
                        VisibleActors.Add(actor);
                    }
                }
                else
                {
                    VisibleActors.Add(actor);
                }
            }
            RepositionVisibleActors(duration);
            int actorIndex = VisibleActors.IndexOf(actor);
            if (actorIndex >= 0)
            {
                Vector2 targetPosition = GetPivotPositionByIndex(actorIndex, VisibleActors.Count);
                EnsureActorShown(actor, targetPosition, showDirection, duration);
            }
        }
        #endregion

        #region Unity Methods
        private void OnValidate()
        {
            if (!RealtimeLayoutPreview) return;
            if (!AutomaticDistribution) return;
            if (MaxActorsInScene < 1) MaxActorsInScene = 1;
            HorizontalUsagePercent = Mathf.Clamp(HorizontalUsagePercent, 0.1f, 1f);
            SyncVisibleActorsFromScene();
            RepositionVisibleActors(0f);
        }
        #endregion

        #region Talking Actor Management
        public void UpdateTalkingActor(string actorId)
        {
            if (!IsActorMouthMovementEnabled(actorId)) return;
            ActorData targetActor = FindActorById(actorId);
            if (targetActor == null) return;
            RegisterActorSpeech(targetActor);
            if (AutomaticDistribution) AutoPlaceActorForSpeech(targetActor, "Right", "Left", DefaultTransitionDuration);
            if (targetActor != null) SetActorTalkingState(targetActor, true);
            ActorData[] activeActors = (actorData ?? Array.Empty<ActorData>()).Where(x => x != null && x.gameObject != null && x.gameObject.activeInHierarchy && x != targetActor).ToArray();
            for (int i = 0; i < activeActors.Length; i++)
            {
                SetActorTalkingState(activeActors[i], false);
            }
        }
        public void StopTalkingActor(string actorId)
        {
            //ActorData actor = FindActorById(actorId);
            //if (actor == null) return;
            //SetActorTalkingState(actor, false);
            if (actorData == null) return;
            for (int i = 0; i < actorData.Length; i++)
            {
                SetActorTalkingState(actorData[i], false);
            }
        }
        #endregion

        #region Manual Visibility
        public void ShowActorById(string actorId, string appearDirection, float transitionDuration)
        {
            ActorData actor = FindActorById(actorId);
            if (actor == null) return;
            RegisterActorSpeech(actor);
            float duration = transitionDuration <= 0f ? DefaultTransitionDuration : transitionDuration;
            AutoPlaceActorForSpeech(actor, appearDirection, "Left", duration);
        }
        public void HideActorById(string actorId, string hideDirection, float transitionDuration)
        {
            ActorData actor = FindActorById(actorId);
            if (actor == null) return;
            float duration = transitionDuration <= 0f ? DefaultTransitionDuration : transitionDuration;
            RefreshVisibleActorsState();
            if (VisibleActors.Contains(actor)) VisibleActors.Remove(actor);
            EnsureActorHidden(actor, hideDirection, duration);
            RepositionVisibleActors(duration);
        }
        public void ShowActorById(string actorId)
        {
            ShowActorById(actorId, "Right", DefaultTransitionDuration);
        }
        public void HideActorById(string actorId)
        {
            HideActorById(actorId, "Left", DefaultTransitionDuration);
        }
        private void SetActorTalkingState(ActorData actor, bool isTalking)
        {
            if (actor == null) return;
            ActorBuiltActor builtActor = actor.GetComponent<ActorBuiltActor>();
            if (builtActor == null) return;
            builtActor.SetIsTalking(isTalking);
        }
        public void SetActorMouthMovement(string actorId, bool enabled)
        {
            if (string.IsNullOrWhiteSpace(actorId)) return;
            if (enabled)
            {
                NoMouthMovementActorIds.Remove(actorId);
                return;
            }
            NoMouthMovementActorIds.Add(actorId);
        }
        public bool IsActorMouthMovementEnabled(string actorId)
        {
            if (string.IsNullOrWhiteSpace(actorId)) return true;
            return !NoMouthMovementActorIds.Contains(actorId);
        }
        #endregion
    }
}