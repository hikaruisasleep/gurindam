using UnityEngine;

namespace Gurindam.Dialogue
{
    /// <summary>
    /// Metadata for a dialogue speaker (e.g. Puteri Tujuh, Cindaku, NPCs).
    /// </summary>
    [CreateAssetMenu(fileName = "NewDialogueSpeaker", menuName = "Gurindam/Dialogue/Speaker")]
    public class DialogueSpeaker : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string speakerId;
        [SerializeField] private string displayName;
        [SerializeField] private string subtitle;

        [Header("Visuals")]
        [SerializeField] private Sprite defaultPortrait;
        [SerializeField] private Color accentColor = Color.white;

        public string SpeakerId => speakerId;
        public string DisplayName => displayName;
        public string Subtitle => subtitle;
        public Sprite DefaultPortrait => defaultPortrait;
        public Color AccentColor => accentColor;
    }
}
