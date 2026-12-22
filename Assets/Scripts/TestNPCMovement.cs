using System.Collections.Generic;
using UnityEngine;
using Mirror;


public class TestNPCMovement : NetworkBehaviour
{
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float moveRadius = 5f;

    private Vector3 targetPosition;

    public override void OnStartServer()
    {
        ChooseNewTarget();
    }

    [ServerCallback]
    private void Update()
    {
        transform.position = Vector3.MoveTowards(
            transform.position,
            targetPosition,
            moveSpeed * Time.deltaTime
        );

        if (Vector3.Distance(transform.position, targetPosition) < 0.2f)
        {
            ChooseNewTarget();
        }
    }

    [Server]
    private void ChooseNewTarget()
    {
        Vector2 randomPoint = Random.insideUnitCircle * moveRadius;

        targetPosition = new Vector3(
            transform.position.x + randomPoint.x,
            transform.position.y,
            transform.position.z + randomPoint.y
        );
    }
}
