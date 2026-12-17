using UnityEngine;
using UnityEngine.InputSystem;

public class ShopNpc : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private GameObject popup;      
    [SerializeField] private GameObject shopPanel;   
    [SerializeField] private float interactRange = 2f;

    private PlayerMovement playerMovement;
    private bool isOpen;

    private void Start()
    {
        playerMovement = player.GetComponent<PlayerMovement>();
        popup.SetActive(false);
        shopPanel.SetActive(false);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (isOpen)
        {
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                SetShop(false);
            return;
        }

        bool inRange = Vector2.Distance(player.position, transform.position) <= interactRange;
        popup.SetActive(inRange);

        if (inRange && keyboard != null && keyboard.fKey.wasPressedThisFrame)
            SetShop(true);
    }

    private void SetShop(bool open)
    {
        isOpen = open;
        shopPanel.SetActive(open);
        playerMovement.enabled = !open;   

        if (open)
            popup.SetActive(false);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactRange);
    }
}