using UnityEngine;

// 나무 종류 하나의 데이터. GameManager 인스펙터에서 수치/스프라이트를 바꿀 수 있다.
// 스프라이트를 비워두면 임시 도형(색 원/사각형)으로 표시된다.
[System.Serializable]
public class TreeSpecies
{
    public string displayName = "나무";
    public string fruitName = "씨앗";

    [Tooltip("물이 있을 때 다 자랄 때까지 걸리는 시간(초)")]
    public float growTime = 30f;
    [Tooltip("다 자란 뒤 열매를 떨어뜨리는 간격(초)")]
    public float produceInterval = 10f;
    [Tooltip("초당 물 소모량 (밭 물 0~1 기준)")]
    public float waterUse = 0.02f;
    [Tooltip("판매 기본 가격")]
    public int basePrice = 5;

    [Header("임시 표시용 색 (스프라이트가 없을 때만)")]
    public Color placeholderColor = Color.green;

    [Header("아트 (선택)")]
    public Sprite saplingSprite;
    public Sprite matureSprite;
    public Sprite fruitSprite;
}
