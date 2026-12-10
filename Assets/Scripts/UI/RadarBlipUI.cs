using UnityEngine;
using UnityEngine.UI;

public class RadarBlipUI : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private RectTransform rect;

    private void Awake()
    {
        if (icon == null) icon = GetComponent<Image>();
        if (rect == null) rect = GetComponent<RectTransform>();
    }

    public void Show(Vector2 anchoredPosition, Color color, float rotationZ, float scale, float alpha)
    {
        gameObject.SetActive(true);
        rect.anchoredPosition = anchoredPosition;
        rect.localRotation = Quaternion.Euler(0f, 0f, rotationZ);
        rect.localScale = Vector3.one * scale;

        Color c = color;
        c.a *= alpha;
        icon.color = c;
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}