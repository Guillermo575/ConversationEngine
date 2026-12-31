using ConversationEngine.GameHelper;
using ConversationEngine.GameHelper;
using ConversationEngine.SceneBuilder;
namespace Game.ConversationBox
{
    public class ConversationFunctions : FunctionHelper
    {
        #region Variables
        private SceneBuilderManager sceneBuilderManager;
        #endregion

        #region Setup
        public void Configure(SceneBuilderManager manager)
        {
            sceneBuilderManager = manager;
        }
        #endregion

        #region Background
        public void SetBackground(string backgroundId)
        {
            if (sceneBuilderManager == null) return;
            sceneBuilderManager.SetBackgroundImage(backgroundId);
        }
        public void ClearBackground()
        {
            if (sceneBuilderManager == null) return;
            sceneBuilderManager.ClearBackgroundImage();
        }
        public void FadeBackground(string backgroundId, float duration)
        {
            if (sceneBuilderManager == null || sceneBuilderManager.imageBackgroundManager == null) return;
            sceneBuilderManager.imageBackgroundManager.fadeDurationIn = duration;
            sceneBuilderManager.SetBackgroundImage(backgroundId);
        }
        public void SetImageTitle(string titleId)
        {
            if (sceneBuilderManager == null) return;
            sceneBuilderManager.SetTitleImage(titleId);
        }
        #endregion

        #region Audio
        public void PlayAudio(string audioId)
        {
            if (sceneBuilderManager == null) return;
            sceneBuilderManager.PlayAudioById(audioId);
        }
        public void StopAudio(string audioId)
        {
            if (sceneBuilderManager == null) return;
            sceneBuilderManager.StopAudioById(audioId);
        }
        #endregion

        #region Body Parts
        public void SetBodyPart(string actorId, string bodyPartId, string resourceId)
        {
            if (sceneBuilderManager == null) return;
            sceneBuilderManager.SetActorBodyPartResource(actorId, bodyPartId, resourceId);
        }
        public void ShowBodyPart(string actorId, string bodyPartId)
        {
            if (sceneBuilderManager == null) return;
            sceneBuilderManager.SetActorBodyPartVisible(actorId, bodyPartId, true);
        }
        public void HideBodyPart(string actorId, string bodyPartId)
        {
            if (sceneBuilderManager == null) return;
            sceneBuilderManager.SetActorBodyPartVisible(actorId, bodyPartId, false);
        }
        #endregion

        #region Actor
        public void ShowActor(string actorId, string position)
        {
            if (sceneBuilderManager == null) return;
            sceneBuilderManager.ShowActor(actorId, position);
        }
        public void HideActor(string actorId)
        {
            if (sceneBuilderManager == null) return;
            sceneBuilderManager.HideActor(actorId);
        }
        public void SetActorMouthMovement(string actorId, bool enabled)
        {
            if (sceneBuilderManager == null) return;
            sceneBuilderManager.SetActorMouthMovement(actorId, enabled);
        }
        #endregion

        #region Variables
        public void SetVariable(string variableName, string value)
        {
            DictionaryHelper.setValueDict(variableName, value);
        }
        public string GetVariable(string variableName)
        {
            return DictionaryHelper.getValueDict(variableName);
        }
        public void IncrementVariable(string variableName, int amount)
        {
            int currentValue = 0;
            string valueText = DictionaryHelper.getValueDict(variableName);
            if (!string.IsNullOrWhiteSpace(valueText)) int.TryParse(valueText, out currentValue);
            DictionaryHelper.setValueDict(variableName, (currentValue + amount).ToString());
        }
        public void DecrementVariable(string variableName, int amount)
        {
            IncrementVariable(variableName, -amount);
        }
        #endregion
    }
}