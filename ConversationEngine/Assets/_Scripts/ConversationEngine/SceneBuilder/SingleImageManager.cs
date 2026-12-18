using System;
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
        public float fadeDurationIn = 0.5f;
        public float fadeDurationOut = 0.5f;
        private void Start()
        {
            setImageBySprite(backgroundImage != null ? backgroundImage.sprite : null);
        }
        private void Awake()
        {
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
            backgroundImage.sprite = sprite;
            var imageColor = backgroundImage.color;
            imageColor.a = sprite == null ? 0f : 1f;
            backgroundImage.color = imageColor;
        }
    }
}