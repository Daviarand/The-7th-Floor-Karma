using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>Teks cerita di bawah layar dengan efek mengetik.</summary>
public class StoryPanel : MonoBehaviour
{
    public GameObject panel;
    public TMP_Text text;
    [Tooltip("Khusus bunyi ketikan, supaya tidak memotong efek suara lain")] public AudioSource typingSource;
    public AudioClip typingClip;
    public float typingSpeed = 0.04f;
    public float readDelay = 2.5f;

    Coroutine routine;

    public bool IsPlaying => routine != null;

    void Awake() => panel.SetActive(false);

    /// <summary>Cerita baru menggantikan yang sedang tampil.</summary>
    public void Play(string[] lines)
    {
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Run(lines));
    }

    IEnumerator Run(string[] lines)
    {
        panel.SetActive(true);
        foreach (var line in lines)
        {
            text.text = line;
            text.maxVisibleCharacters = 0;
            if (typingSource != null && typingClip != null)
            {
                typingSource.clip = typingClip;
                typingSource.loop = true;
                typingSource.Play();
            }
            for (int i = 1; i <= line.Length; i++)
            {
                text.maxVisibleCharacters = i;
                yield return new WaitForSeconds(typingSpeed);
            }
            if (typingSource != null) typingSource.Stop();
            yield return new WaitForSeconds(readDelay);
        }
        panel.SetActive(false);
        routine = null;
    }
}
