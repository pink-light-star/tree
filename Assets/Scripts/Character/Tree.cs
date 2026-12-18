using UnityEngine;
using System.Collections;
using UnityEditor.Rendering;
using UnityEngine.UI;

public class Tree : MonoBehaviour
{
    public TreeData data;
    [SerializeField] private Slider hpSlider;
    private float currentHP;
    private Renderer rend;
    private Material originalMat;
    private Material whiteMat;
    private Vector3 homePos;
    private Vector3 targetPos;

    void Start()
    {
        currentHP = data.maxHP;
        hpSlider.maxValue = data.maxHP;
        hpSlider.value = currentHP;
        rend = GetComponent<Renderer>();
        originalMat = rend.sharedMaterial;
        whiteMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        homePos = transform.position;
        targetPos = homePos;
    }

    void Update()
    {
        transform.position = Vector3.MoveTowards(transform.position, targetPos, data.moveSpeed * Time.deltaTime);
        if (Vector3.Distance(transform.position, targetPos) < 0.1f)
        {
            Vector2 r = Random.insideUnitCircle * 5f;
            targetPos = homePos + new Vector3(r.x, 0f, r.y);
        }

        hpSlider.transform.rotation = Camera.main.transform.rotation;
    }

    public void TakeDamage(float damage)
    {
        currentHP -= damage;
        hpSlider.value = currentHP;
        StartCoroutine(Flash());
        if (currentHP <= 0f)
        {
            Die();
        }
    }

    IEnumerator Flash()
    {
        rend.sharedMaterial = whiteMat;
        yield return new WaitForSeconds(0.1f);
        rend.sharedMaterial = originalMat;
    }

    void Die()
    {
        if (data.dropItemPrefab != null)
        {
            Instantiate(data.dropItemPrefab, transform.position, Quaternion.identity);
        }

        Destroy(gameObject);
    }
}