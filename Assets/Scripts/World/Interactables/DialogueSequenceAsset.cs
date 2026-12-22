using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Reusable dialogue script asset for NPCs, supporting multi-page text and optional voice cue.
/// </summary>
[CreateAssetMenu(fileName = "Dialogue_New", menuName = "Lumenfall/Dialogue/Dialogue Sequence")]
public class DialogueSequenceAsset : ScriptableObject
{
    [SerializeField] private string speakerName = "Traveler";
    [TextArea(3, 6)]
    [SerializeField] private string[] pages = new string[0];
    [SerializeField] private SoundCue voiceCue;

    /// <summary>Gets the speaker header shown in the dialogue box.</summary>
    public string SpeakerName => speakerName;

    /// <summary>Gets the ordered dialogue pages.</summary>
    public string[] Pages => pages;

    /// <summary>Gets the optional NPC voice cue played when dialogue starts or advances.</summary>
    public SoundCue VoiceCue => voiceCue;

#if UNITY_EDITOR
    /// <summary>
    /// Populates fields from an Editor builder script.
    /// </summary>
    public void Configure(string speaker, string[] dialoguePages, SoundCue cue = default)
    {
        speakerName = speaker;
        pages = dialoguePages ?? new string[0];
        voiceCue = cue;
    }
#endif
}
