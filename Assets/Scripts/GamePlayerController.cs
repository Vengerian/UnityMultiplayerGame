
using Mirror;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class GamePlayerController : NetworkBehaviour
{
    [SyncVar] public string nickname = "";
    [SyncVar] public int level = 1;

    [SyncVar] public PlayerRole role = PlayerRole.None;

    [SerializeField] private float moveSpeed = 5f;

    private CharacterController characterController;
    private Animator animator;

    [SyncVar(hook = nameof(OnWalkingChanged))]
    private bool isWalking;

    private Vector3 serverMoveInput;

    [SerializeField] private float turnSpeed = 180f;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();

        // Animator может находиться на дочерней модели персонажа.
        animator = GetComponentInChildren<Animator>();
    }

    public override void OnStartClient()
    {
        base.OnStartClient();
        SetWalkingAnimation(isWalking);
        StartCoroutine(CheckPositionAfterSpawn());
    }

    private void Update()
    {
        // Сервер перемещает персонажа каждый кадр,
        // используя последнее полученное направление.
        if (isServer)
        {
            if (characterController == null)
                characterController = GetComponent<CharacterController>();

            float turn = serverMoveInput.x;

            // Поворачиваем персонажа
            transform.Rotate(0f, turn * turnSpeed * Time.deltaTime, 0f);

            // Движение вперёд или назад относительно направления персонажа
            Vector3 movement = transform.forward * serverMoveInput.z;

            // Если нажаты A или D — тоже идём вперёд
            if (Mathf.Abs(turn) > 0.01f && Mathf.Abs(serverMoveInput.z) < 0.01f)
                movement = transform.forward;

            characterController.SimpleMove(movement * moveSpeed);
        }

        // Ввод обрабатывает только владелец персонажа.
        if (!isLocalPlayer || !NetworkClient.ready)
            return;

        if (ChatUI.IsChatOpen)
        {
            CmdMove(Vector3.zero);
            return;
        }

        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");

        Vector3 input = new Vector3(x, 0f, z);

        if (input.sqrMagnitude > 1f)
            input.Normalize();

        CmdMove(input);
    }

    [Command]
    private void CmdMove(Vector3 input)
    {
        serverMoveInput = Vector3.ClampMagnitude(input, 1f);

        // Анимация ходьбы включается только при движении вперёд или назад.
        isWalking = Mathf.Abs(serverMoveInput.z) > 0.01f;
    }

    private void OnWalkingChanged(bool oldValue, bool newValue)
    {
        SetWalkingAnimation(newValue);
    }

    private void SetWalkingAnimation(bool walking)
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (animator != null &&
            animator.runtimeAnimatorController != null)
        {
            animator.SetBool("IsWalking", walking);
        }
    }

    private Coroutine keepAliveCoroutine;

    public override void OnStartLocalPlayer()
    {
        base.OnStartLocalPlayer();

        // Подключаем камеру только к локальному персонажу.
        CameraFollow cameraFollow = Camera.main != null
            ? Camera.main.GetComponent<CameraFollow>()
            : null;

        if (cameraFollow != null)
        {
            cameraFollow.SetTarget(transform);
        }
        else
        {
            Debug.LogError("CameraFollow не найден на Main Camera!");
        }

        keepAliveCoroutine = StartCoroutine(KeepAliveLoop());
    }

    public override void OnStopLocalPlayer()
    {
        if (keepAliveCoroutine != null)
            StopCoroutine(keepAliveCoroutine);

        base.OnStopLocalPlayer();
    }

    private IEnumerator KeepAliveLoop()
    {
        while (true)
        {
            yield return new WaitForSecondsRealtime(2f);
            CmdKeepAlive();
        }
    }

    [Command]
    private void CmdKeepAlive()
    {
        CustomNetworkManager manager =
            NetworkManager.singleton as CustomNetworkManager;

        if (manager != null)
            manager.ServerReceiveKeepAlive(this);
    }

    private IEnumerator CheckPositionAfterSpawn()
    {
        yield return new WaitForSeconds(1f);

        Debug.Log(
            $"[POSITION CHECK] " +
            $"isServer={isServer}, " +
            $"isClient={isClient}, " +
            $"isLocalPlayer={isLocalPlayer}, " +
            $"position={transform.position}"
        );
    }
}
