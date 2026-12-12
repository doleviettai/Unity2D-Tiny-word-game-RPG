using TMPro;
using UnityEngine;

public class QuestNotice : MonoBehaviour
{
    [SerializeField] private TMP_Text text;
    private float until;
    private void OnEnable() => QuestEvents.OnNotice += Show;
    private void OnDisable() => QuestEvents.OnNotice -= Show;
    private void Start() { if (text != null) text.gameObject.SetActive(false); }
    private void Show(string message)
    {
        if (text == null) return;
        text.text = message;
        text.gameObject.SetActive(true);
        until = Time.unscaledTime + 4;
    }
    private void Update()
    {
        if (text != null && text.gameObject.activeSelf && Time.unscaledTime > until) text.gameObject.SetActive(false);
    }
}
