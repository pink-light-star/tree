using UnityEngine;
using UnityEngine.InputSystem;

// 상점 NPC (박채완 님): 가까이 가면 "상점 [F]" 가 뜨고, F 로 상점을 열고 Esc 로 닫는다.
// 통합본: 씬에 ShopUI(골드로 물건 사는 상점 창)가 있으면 그걸 열고, 없으면 예전처럼 shopPanel 을 켠다.
// 플레이어는 PlayerMovement(Main 씬 프리팹)와 TopDownPlayer(Farm 씬) 둘 다 됨.
public class ShopNpc : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private GameObject popup;
    [Tooltip("ShopUI 가 없을 때 켜고 끄는 상점 판 (Main 씬의 Canvas > ShopPanel)")]
    [SerializeField] private GameObject shopPanel;
    [Tooltip("골드로 물건을 사는 상점 창. 비워 두면 씬에서 찾음")]
    [SerializeField] private ShopUI shopUI;
    [SerializeField] private float interactRange = 2f;

    private PlayerMovement playerMovement;
    private bool panelOpen;

    private void Start()
    {
        if (player == null)
        {
            var tdp = FindAnyObjectByType<TopDownPlayer>();
            if (tdp != null) player = tdp.transform;
            else
            {
                var pm = FindAnyObjectByType<PlayerMovement>();
                if (pm != null) player = pm.transform;
            }
        }
        if (shopUI == null) shopUI = FindAnyObjectByType<ShopUI>(FindObjectsInactive.Include);
        if (player != null) playerMovement = player.GetComponent<PlayerMovement>();
        if (popup != null) popup.SetActive(false);
        if (shopPanel != null) shopPanel.SetActive(false);
    }

    private bool IsOpen => shopUI != null ? shopUI.IsOpen : panelOpen;

    private void Update()
    {
        if (player == null) return;
        Keyboard keyboard = Keyboard.current;

        if (IsOpen)
        {
            if (popup != null) popup.SetActive(false);
            // ShopUI 는 스스로 Esc 로 닫힘. 판만 있을 때는 여기서 닫음
            if (shopUI == null && keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                SetShop(false);
            return;
        }
        if (shopUI != null && playerMovement != null && !playerMovement.enabled) playerMovement.enabled = true;

        bool inRange = Vector2.Distance(player.position, transform.position) <= interactRange;
        if (popup != null) popup.SetActive(inRange);

        // 방금 Esc 로 닫은 프레임에는 다시 열지 않음
        if (shopUI != null && shopUI.ClosedFrame == Time.frameCount) return;
        if (inRange && keyboard != null && keyboard.fKey.wasPressedThisFrame)
            SetShop(true);
    }

    private void SetShop(bool open)
    {
        if (shopUI != null)
        {
            if (open) shopUI.Open(); else shopUI.Close();
        }
        else
        {
            panelOpen = open;
            if (shopPanel != null) shopPanel.SetActive(open);
        }
        // TopDownPlayer 는 상점 창이 열려 있으면 스스로 멈춤. PlayerMovement 는 여기서 멈춤
        if (playerMovement != null) playerMovement.enabled = !open;

        if (open && popup != null)
            popup.SetActive(false);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactRange);
    }
}
