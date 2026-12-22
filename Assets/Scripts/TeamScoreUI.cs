using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class TeamScoreUI : MonoBehaviour
{
    [SerializeField] private TMP_Text scoreText;

    private TeamScore teamScore;

    private void Start()
    {
        TeamScore.ScoreChanged += UpdateScore;
    }

    private void Update()
    {
        if (teamScore != null)
            return;

        TeamScore[] scores = FindObjectsByType<TeamScore>(
            FindObjectsSortMode.None
        );

        if (scores.Length > 0)
        {
            teamScore = scores[0];
            UpdateScore(teamScore.score);
        }
    }

    private void UpdateScore(int newScore)
    {
        scoreText.text = "Очки команды: " + newScore;
    }

    private void OnDestroy()
    {
        TeamScore.ScoreChanged -= UpdateScore;
    }
}
