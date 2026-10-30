using UnityEngine;

/// <summary>
///  аждый кадр сдвигает подлодку на вектор течени€.
/// </summary>
public class CurrentDriftApplier : MonoBehaviour
{
    private void Update()
    {
        if (UnderwaterCurrentField.Instance == null) return;

        Vector3 current = UnderwaterCurrentField.Instance.GetCurrentAt(transform.position);
        transform.position += current * Time.deltaTime;
    }
}