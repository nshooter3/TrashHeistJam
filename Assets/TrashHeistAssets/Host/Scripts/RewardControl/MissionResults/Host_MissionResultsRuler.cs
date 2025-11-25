using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

public class Host_MissionResultsRuler : MonoBehaviour
{
    [SerializeField] private List<TMP_Text> labels = new List<TMP_Text>();

    void Awake()
    {
        if (labels == null || labels.Count == 0)
        {
            labels = GetComponentsInChildren<TMP_Text>(true)
                .OrderBy(t => ((RectTransform)t.transform).anchoredPosition.x)
                .ToList();
        }
    }


    public void SetMax(int max)
    {
        if (labels == null || labels.Count == 0) 
            return;

        int n = labels.Count;
        if (n == 1) 
        { 
            labels[0].text = max.ToString(); 
            return; 
        }

        for (int i = 0; i < n; i++)
        {
            if (i == 0) 
            { 
                labels[i].text = "0"; 
                continue; 
            }

            if (i == n - 1) 
            { 
                labels[i].text = max.ToString(); 
                continue; 
            }
            float t = (float)i / (n - 1);
            int value = Mathf.RoundToInt(max * t);
            labels[i].text = value.ToString();
        }
    }
}
