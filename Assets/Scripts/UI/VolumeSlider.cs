using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 설정 창의 소리 크기 막대 하나 (효과음 또는 BGM). 옆에 % 를 보여 줌.
// 효과음 막대는 놓을 때 소리를 한 번 내서 크기를 들려 준다.
[RequireComponent(typeof(Slider))]
public class VolumeSlider : MonoBehaviour, IPointerUpHandler
{
    [Tooltip("켜면 BGM, 끄면 효과음")]
    [SerializeField] private bool isBgm;
    [SerializeField] private Text percentLabel;

    private Slider slider;

    private void Awake()
    {
        slider = GetComponent<Slider>();
        slider.SetValueWithoutNotify(isBgm ? SoundSettings.Bgm : SoundSettings.Sfx);
        slider.onValueChanged.AddListener(Change);
        ShowPercent();
    }

    private void Change(float value)
    {
        if (isBgm) SoundSettings.Bgm = value;
        else SoundSettings.Sfx = value;
        ShowPercent();
    }

    private void ShowPercent()
    {
        if (percentLabel != null) percentLabel.text = Mathf.RoundToInt(slider.value * 100f) + "%";
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!isBgm && GameSounds.Instance != null) GameSounds.Instance.Play(GameSounds.Instance.treeHit, 0.9f);
    }
}
