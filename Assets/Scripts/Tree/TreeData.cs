using UnityEngine;

// 나무 종류 하나의 데이터.
// Project 창에서 우클릭 → Create → 통나무즈 → 나무 데이터 로 새 나무 종류를 만들 수 있다.
// FarmTree 의 data 칸에 넣으면, 게임이 시작될 때 이 값으로 나무 그림·베기·움직임이 정해진다.
[CreateAssetMenu(menuName = "통나무즈/나무 데이터", fileName = "새 나무", order = 0)]
public class TreeData : ScriptableObject
{
    [Header("이름")]
    public string displayName = "나무";

    [Header("그림 (비워두면 씬에 있던 그림 그대로)")]
    public Sprite crownSprite;
    public Sprite stumpSprite;

    [Header("베기")]
    [Tooltip("나무 단계. 이보다 낮은 단계 무기로는 데미지가 안 들어감")]
    [Min(1)] public int tier = 1;
    [Tooltip("같은 단계 무기로 몇 방에 쓰러지는지. 무기가 한 단계 높을 때마다 1방씩 줄어듦")]
    [Min(1)] public int hitsToFell = 4;
    [Tooltip("쓰러진 뒤 다시 자라기까지 걸리는 시간(초)")]
    [Min(0f)] public float regrowSeconds = 20f;

    [Tooltip("베면 받는 코인")]
    [Min(0)] public int coins = 5;

    [Header("움직임")]
    [Tooltip("평소 어슬렁거리는 속도")]
    public float wanderSpeed = 1.2f;
    [Tooltip("처음 자리에서 이만큼(칸)까지만 돌아다님")]
    public float wanderRadius = 5f;
    [Tooltip("플레이어가 이만큼(칸) 안으로 오면 도망감")]
    public float fleeRadius = 3.5f;
    [Tooltip("도망가는 속도 (플레이어 걷기 4, 달리기 6.5)")]
    public float fleeSpeed = 3f;
    [Tooltip("이만큼(초) 도망치면 지침")]
    public float staminaSeconds = 2.5f;
    [Tooltip("지쳐서 쉬는 시간(초). 이때가 벨 기회")]
    public float restSeconds = 2.4f;

    public void ApplyTo(FarmTree tree, WanderMob mover)
    {
        if (tree != null)
        {
            tree.species = displayName;
            tree.hitsToFell = hitsToFell;
            tree.tier = tier;
            tree.regrowSeconds = regrowSeconds;
            tree.coins = coins;
            if (crownSprite != null && tree.crown != null) tree.crown.sprite = crownSprite;
            if (stumpSprite != null && tree.stump != null) tree.stump.sprite = stumpSprite;
        }
        if (mover != null)
        {
            mover.mobName = displayName;
            mover.speed = wanderSpeed;
            mover.wanderRadius = wanderRadius;
            mover.fleeRadius = fleeRadius;
            mover.fleeSpeed = fleeSpeed;
            mover.staminaSeconds = staminaSeconds;
            mover.restSeconds = restSeconds;
        }
    }
}
