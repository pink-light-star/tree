using UnityEngine;
using UnityEngine.UI;

// 인벤토리 창의 캐릭터 그림. 농장에 있는 플레이어의 몸·무기·손을 그대로 비춰 줌
// (무기를 바꿔 들거나 숨 쉬는 모습도 게임과 똑같이 나옴).
// 플레이어가 없는 씬(UI 실험)에서는 서 있는 그림만 보여 줌.
[DefaultExecutionOrder(100)]   // PlayerAnimation 이 그림을 고른 다음에
public class CharacterPreview : MonoBehaviour
{
    [SerializeField] private Image body;
    [SerializeField] private Image weapon;
    [SerializeField] private Image[] hands;
    [Tooltip("플레이어가 없을 때 보여 줄 그림")]
    [SerializeField] private Sprite standing;
    [Tooltip("무기만 그리던 예전 그림. 플레이어가 있으면 숨김")]
    [SerializeField] private GameObject weaponOnly;
    [Tooltip("그림 1픽셀을 화면 몇 픽셀로")]
    [SerializeField] private float scale = 4f;
    [Tooltip("상자 가운데에서 발까지의 높이 (화면 픽셀)")]
    [SerializeField] private float feetY = -100f;

    private const float ArtPixelsPerUnit = 32f;
    private TopDownPlayer player;

    private void Start()
    {
        player = FindAnyObjectByType<TopDownPlayer>();
        if (weaponOnly != null) weaponOnly.SetActive(player == null);
        if (player != null) return;

        weapon.enabled = false;
        foreach (Image hand in hands) hand.enabled = false;
        body.enabled = standing != null;
        if (standing == null) return;
        SetSprite(body, standing);
        body.rectTransform.anchoredPosition = new Vector2(0f, feetY);
    }

    private void LateUpdate()
    {
        if (player == null) return;
        Copy(player.body, body);
        Copy(player.heldWeapon, weapon);
        for (int i = 0; i < hands.Length; i++)
        {
            bool has = player.heldHands != null && i < player.heldHands.Length;
            Copy(has ? player.heldHands[i] : null, hands[i]);
        }
    }

    // 게임 속 그림 하나를 창의 그림으로 (자리는 플레이어 발 기준)
    private void Copy(SpriteRenderer from, Image to)
    {
        bool show = from != null && from.enabled && from.sprite != null;
        to.enabled = show;
        if (!show) return;
        SetSprite(to, from.sprite);
        Vector2 offset = from.transform.position - player.transform.position;
        RectTransform rt = to.rectTransform;
        rt.anchoredPosition = new Vector2(0f, feetY) + offset * (ArtPixelsPerUnit * scale);
        rt.localRotation = from.transform.localRotation;
        rt.localScale = new Vector3(from.flipX ? -1f : 1f, from.flipY ? -1f : 1f, 1f);
    }

    private void SetSprite(Image image, Sprite sprite)
    {
        Rect rect = sprite.rect;
        image.sprite = sprite;
        image.rectTransform.pivot = new Vector2(sprite.pivot.x / rect.width, sprite.pivot.y / rect.height);
        image.rectTransform.sizeDelta = rect.size * scale;
    }
}
