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
        public void setImageByIndex(int index)
        {
            if (index >= 0 && index < imageLibrary.Count)
            {
                backgroundImage.sprite = imageLibrary[index].SpriteObject;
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
                backgroundImage.sprite = img.First().SpriteObject;
            }
        }
    }
}