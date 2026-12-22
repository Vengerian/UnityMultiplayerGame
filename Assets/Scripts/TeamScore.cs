using Mirror;
using System;
using System.Collections.Generic;
using UnityEngine;


public class TeamScore : NetworkBehaviour
{
    [SyncVar(hook = nameof(OnScoreChanged))]
    public int score = 0;

    public static event Action<int> ScoreChanged;

    [Server]
    public void AddScore(int amount)
    {
        if (amount <= 0)
            return;

        score += amount;
    }

    private void OnScoreChanged(int oldScore, int newScore)
    {
        ScoreChanged?.Invoke(newScore);
    }

}
