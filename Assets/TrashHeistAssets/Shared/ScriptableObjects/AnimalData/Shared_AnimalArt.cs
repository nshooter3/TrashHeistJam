using UnityEngine;

[CreateAssetMenu(fileName = "AnimalArt", menuName = "Trash Heist/Scriptable Objects/Animal Art")]
public class Shared_AnimalArt : ScriptableObject
{
    public Sprite avatarSprite;
    public Sprite happySprite;
    public Sprite hurtSprite;
    public Sprite evilSprite;

    public Sprite GetEmotionSprite(EmotionType emotion)
    {
        return emotion switch
        {
            EmotionType.Happy => happySprite,
            EmotionType.Hurt => hurtSprite,
            EmotionType.Evil => evilSprite,
            _ => avatarSprite,
        };
    }
}
