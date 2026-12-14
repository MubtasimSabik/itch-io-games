using System.Linq;
using Managers;
using TMPro;
using UnityEngine;

namespace Controllers
{
    public class HighscoreDisplay : MonoBehaviour
    {
        public Transform container;       
        public GameObject scoreRowPrefab;  

        private void Start()
        {
            if (HighscoreManager.Instance != null)
            {
                DisplayScores();
            }
        }
    
        public void DisplayScores()
        {
            foreach (Transform child in container)
            {
                Destroy(child.gameObject); // clear old rows
            }
            
            var sortedScores = HighscoreManager.Instance.scores
                .OrderByDescending(s => s.time)
                .Take(15)
                .ToList();

            for (var i = 0; i < sortedScores.Count; i++)
            {
                var row = Instantiate(scoreRowPrefab, container);
                var texts = row.GetComponentsInChildren<TMP_Text>();

                if (texts.Length >= 2)
                {
                    texts[0].text = sortedScores[i].name;
                    texts[1].text = FormatTime(sortedScores[i].time);

                    // top score in yellow
                    if (i == 0)
                    {
                        texts[0].color = Color.yellow;
                        texts[1].color = Color.yellow;
                        texts[0].fontSize += 4;
                        texts[1].fontSize += 4;
                    }
                }
            }
        }
        

        private string FormatTime(float time)
        {
            var mins = Mathf.FloorToInt(time / 60f);
            var secs = Mathf.FloorToInt(time % 60f);
            return $"{mins:00}:{secs:00}";
        }
    }
}