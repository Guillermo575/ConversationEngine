using System;
using System.Collections;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace ConversationEngine.SceneBuilder
{
    [System.Serializable]
    public class ImageLibraryEntry
    {
        public string Id;
        public Sprite SpriteObject;
    }
    public class SingleImageManager : MonoBehaviour
    {
        public Image backgroundImage;
        public List<ImageLibraryEntry> imageLibrary;
        public float fadeDurationIn = 0.1f;
        public float fadeDurationOut = 0.1f;
        private Coroutine spriteTransitionCoroutine;
        private void Start()
        {
            if (backgroundImage == null) return;
            if (backgroundImage.sprite == null)
            {
                backgroundImage.sprite = null;
                backgroundImage.color = new Color(0f, 0f, 0f, 0f);
                return;
            }
            setImageBySprite(backgroundImage != null ? backgroundImage.sprite : null);
        }
        private void Awake()
        {
            if (backgroundImage == null) return;
            if (backgroundImage.sprite == null)
            {
                backgroundImage.sprite = null;
                backgroundImage.color = new Color(0f, 0f, 0f, 0f);
                return;
            }
            setImageBySprite(backgroundImage != null ? backgroundImage.sprite : null);
        }
        public void setImageByIndex(int index)
        {
            if (index >= 0 && index < imageLibrary.Count)
            {
                setImageBySprite(imageLibrary[index].SpriteObject);
            }
            else
            {
                Debug.LogWarning("Índice fuera de límite");
            }
        }
        public void setImageById(string Id)
        {
            var img = (from x in imageLibrary where x.Id == Id select x).ToList();
            if (img.Count > 0)
            {
                setImageBySprite(img.First().SpriteObject);
            }
        }
        public void setImageBySprite(Sprite sprite)
        {
            if (backgroundImage == null) return;
            if (spriteTransitionCoroutine != null) StopCoroutine(spriteTransitionCoroutine);
            spriteTransitionCoroutine = StartCoroutine(transitionSprite(sprite));
        }
        private IEnumerator transitionSprite(Sprite sprite)
        {
            var hasSprite = sprite != null;
            var duration = Mathf.Max(0f, hasSprite ? fadeDurationIn : fadeDurationOut);
            var fromColor = hasSprite ? new Color(0f, 0f, 0f, 1f) : new Color(1f, 1f, 1f, 1f);
            var toColor = hasSprite ? new Color(1f, 1f, 1f, 1f) : new Color(0f, 0f, 0f, 0f);
            if (hasSprite) backgroundImage.sprite = sprite;
            backgroundImage.color = fromColor;
            if (duration <= 0f)
            {
                backgroundImage.color = toColor;
                if (!hasSprite) backgroundImage.sprite = null;
                spriteTransitionCoroutine = null;
                yield break;
            }
            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                backgroundImage.color = Color.Lerp(fromColor, toColor, t);
                yield return null;
            }
            backgroundImage.color = toColor;
            if (!hasSprite) backgroundImage.sprite = null;
            spriteTransitionCoroutine = null;
        }
    }
}