using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class UnitMovement : MonoBehaviour
{
    [Header("Настройки")]
    [SerializeField] private float speed = 5f;
    [SerializeField] private float rotationSpeed = 20f;
    [SerializeField] private LayerMask groundLayer;

    [Header("NavMesh")]
    [SerializeField] private float stoppingDistance = 0.2f;

    private float verticalVelocity = 0f;
    [SerializeField] private float gravity = -20f;

    private CharacterController controller;
    private NavMeshAgent agent;
    private Camera mainCamera;

    private InputAction moveAction;
    private InputAction rightClickAction;
    private InputSystem_Actions actions;

    private bool agentMode = false;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        agent = GetComponent<NavMeshAgent>();
        mainCamera = Camera.main;

        agent.updateRotation = false;
        agent.stoppingDistance = stoppingDistance;
        agent.speed = speed;

        actions = new InputSystem_Actions();

        moveAction = actions.Player.Move;
        rightClickAction = actions.UI.RightClick;

        rightClickAction.performed += OnRightClick;
        actions.Enable();
    }

    void OnDestroy()
    {
        if (rightClickAction != null) rightClickAction.performed -= OnRightClick;
        if (actions != null) actions.Disable();
    }

    void Update()
    {
        UpdateAgentSpeed();
        HandleAgentMode();
        AlwaysLookAtMouse();
    }

    void UpdateAgentSpeed()
    {
        agent.speed = speed * PlayerActionState.SpeedMultiplier;
    }

    void HandleAgentMode()
    {
        Vector2 inputVector = moveAction.ReadValue<Vector2>();
        bool wasdPressed = inputVector.magnitude >= 0.1f;

        if (wasdPressed && agentMode)
        {
            if (agent.isOnNavMesh) agent.ResetPath();
            agentMode = false;
            controller.enabled = true;
            verticalVelocity = -2f;
        }

        // --- Ручной режим ---
        if (!PlayerActionState.BlockMovement && !agentMode)
        {
            controller.enabled = true;
            agent.isStopped = true;
            Move(inputVector);
            ApplyGravity();
            return;
        }

        // --- Агентный режим ---
        if (agentMode)
        {
            if (!PlayerActionState.BlockMovement)
            {
                if (agent.isOnNavMesh) agent.isStopped = false;
                controller.enabled = false;

                if (agent.hasPath && agent.remainingDistance <= agent.stoppingDistance)
                {
                    agent.ResetPath();
                    agentMode = false;
                    controller.enabled = true;
                    verticalVelocity = -2f;
                }
            }
            else
            {
                if (agent.isOnNavMesh) agent.isStopped = true;
            }
            return;
        }

        ApplyGravity();
    }

    void OnRightClick(InputAction.CallbackContext ctx)
    {
        if (!ctx.performed) return;
        if (PlayerActionState.BlockMovement) return;

        Ray ray = mainCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
        if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, groundLayer))
        {
            if (agent.isOnNavMesh)
            {
                agentMode = true;
                agent.isStopped = false;
                agent.SetDestination(hit.point);
            }
            else
            {
                Debug.LogWarning("Персонаж не на NavMesh — путь не построен. Проверь Bake и позицию персонажа.");
            }
        }
    }

    void Move(Vector2 inputVector)
    {
        if (inputVector.magnitude < 0.1f) return;

        Vector3 moveDirection = new Vector3(inputVector.x, 0f, inputVector.y).normalized;
        controller.Move(moveDirection * speed * PlayerActionState.SpeedMultiplier * Time.deltaTime);
    }

    void ApplyGravity()
    {
        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;

        verticalVelocity += gravity * Time.deltaTime;
        controller.Move(new Vector3(0f, verticalVelocity, 0f) * Time.deltaTime);
    }

    void AlwaysLookAtMouse()
    {
        Vector2 mousePos = Mouse.current.position.ReadValue();
        Ray ray = mainCamera.ScreenPointToRay(mousePos);

        if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, groundLayer))
        {
            Vector3 lookPoint = new Vector3(hit.point.x, transform.position.y, hit.point.z);

            Vector3 directionToMouse = (lookPoint - transform.position).normalized;

            if (directionToMouse.magnitude < 0.01f) return;

            float angle = Mathf.Atan2(directionToMouse.x, directionToMouse.z) * Mathf.Rad2Deg;
            Quaternion targetRotation = Quaternion.Euler(0f, angle, 0f);

            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }
    }
}
