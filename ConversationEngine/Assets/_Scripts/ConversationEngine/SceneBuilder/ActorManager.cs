using ConversationEngine.SceneBuilder.ActorBuilder;
using System;
using System.Linq;
using ConversationEngine.SceneBuilder.ActorBuilder;
using UnityEngine;
namespace ConversationEngine.SceneBuilder
{
    public class ActorManager : MonoBehaviour
    {
        public ActorData[] actorData;
        public ActorData FindActorById(string actorId)
        {
            if (string.IsNullOrWhiteSpace(actorId)) return null;
            ActorData[] actors = actorData ?? Array.Empty<ActorData>();
            return actors.FirstOrDefault(x => x != null && x.Id.ToUpper() == actorId.ToUpper());
        }
        public void UpdateTalkingActor(string actorId)
        {
            ActorData targetActor = FindActorById(actorId);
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
        private void SetActorTalkingState(ActorData actor, bool isTalking)
        {
            if (actor == null) return;
            ActorBuiltActor builtActor = actor.GetComponent<ActorBuiltActor>();
            if (builtActor == null) return;
            builtActor.SetIsTalking(isTalking);
        }
    }
}