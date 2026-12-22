using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// "~하시겠습니까?" 예 / 아니오 창. 예 = 버튼이나 Enter, 아니오 = 버튼이나 Esc.
// 쓰는 법: confirm.Open("상점으로 가시겠습니까?", 예를_눌렀을_때_할_함수);
// 화면 부품은 메뉴 Tree > Build Legacy UI 가 만든다. 열려 있는 동안 플레이어는 멈춤 (GameUIController.AnyWindowOpen).
public class ConfirmDialog : MonoBehaviour
{
    [SerializeField] private GameObject window;
    [SerializeField] private Text questionLabel;
    [SerializeField] private Button yesButton;
    [SerializeField] private Button noButton;

    private Action onYes;
    private int closedFrame = -1;

    // 닫은 바로 그 프레임도 열린 것으로 침 (같은 Esc 가 설정 창까지 열지 않게)
    public bool IsOpen => (window != null && window.activeSelf) || closedFrame == Time.frameCount;

    private void Awake()
    {
        yesButton.onClick.AddListener(Yes);
        noButton.onClick.AddListener(No);
        window.SetActive(false);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !window.activeSelf) return;
        if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame) Yes();
        else if (keyboard.escapeKey.wasPressedThisFrame) No();
    }

    public void Open(string question, Action yes)
    {
        questionLabel.text = question;
        onYes = yes;
        window.SetActive(true);
    }

    public void Yes()
    {
        Action action = onYes;
        No();
        if (action != null) action();
    }

    public void No()
    {
        onYes = null;
        window.SetActive(false);
        closedFrame = Time.frameCount;
    }
}
