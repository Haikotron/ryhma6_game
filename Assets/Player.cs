using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

[RequireComponent(typeof(CharacterController))]
public class Player : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera playerCamera;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 8f;
    [SerializeField] private float gravity = -20f;

    [Header("Mouse look")]
    [SerializeField] private float mouseSensitivity = 0.1f;
    [SerializeField] private float minCameraPitch = -89f;
    [SerializeField] private float maxCameraPitch = 89f;

    private CharacterController characterController;
    private float verticalVelocity;
    private float cameraPitch;

    [Header("Automatic camera rotation")]
    [SerializeField] private float autoTurnDuration = 0.8f;

    private bool isAutoTurning = false;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();

        if (playerCamera == null)
        {
            playerCamera = GetComponentInChildren<Camera>();
        }

        if (playerCamera == null)
        {
            playerCamera = Camera.main;
        }

        if (playerCamera == null)
        {
            Debug.LogError("Player needs a Camera reference or a camera tagged MainCamera.", this);
        }
    }

    private void Update()
    {
        if (GameUI.IsPlaying && Cursor.lockState == CursorLockMode.Locked)
        {
            if (!isAutoTurning)
            {
                Look();
            }

            Move();
        }
    }

    private void Look()
    {
        if (playerCamera == null || Mouse.current == null)
        {
            return;
        }

        Vector2 mouseDelta = Mouse.current.delta.ReadValue();
        float yaw = mouseDelta.x * mouseSensitivity;
        float pitch = mouseDelta.y * mouseSensitivity;

        transform.Rotate(Vector3.up * yaw);

        cameraPitch = Mathf.Clamp(cameraPitch - pitch, minCameraPitch, maxCameraPitch);
        playerCamera.transform.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
    }

    public void LookTowardsStalls(Transform target)
    {
        if (target == null || playerCamera == null || isAutoTurning)
        {
            return;
        }

        StartCoroutine(AutoTurn(target));
    }

    private IEnumerator AutoTurn(Transform target)
    {
        isAutoTurning = true;

        Vector3 direction = target.position - playerCamera.transform.position;

        Quaternion targetRotation = Quaternion.LookRotation(direction);

        Quaternion startRotation = transform.rotation;
        Quaternion endRotation = Quaternion.Euler(
            0f, targetRotation.eulerAngles.y, 0f);

        float startPitch = cameraPitch;
        float endPitch = Mathf.Clamp(
            Mathf.DeltaAngle(0f, targetRotation.eulerAngles.x),
            minCameraPitch, maxCameraPitch);

        float elapsed = 0f;

        while (elapsed < autoTurnDuration && GameUI.IsPlaying)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / autoTurnDuration);
            t = Mathf.SmoothStep(0f, 1f, t);

            transform.rotation = Quaternion.Slerp(
                startRotation, endRotation, t);

            cameraPitch = Mathf.Lerp(startPitch, endPitch, t);

            playerCamera.transform.localRotation =
                Quaternion.Euler(cameraPitch, 0f, 0f);

            yield return null;
        }

        isAutoTurning = false;
    }

    private void Move()
    {
        if (Keyboard.current == null)
        {
            return;
        }

        Vector2 input = Vector2.zero;
        if (Keyboard.current.wKey.isPressed) input.y += 1f;
        if (Keyboard.current.sKey.isPressed) input.y -= 1f;
        if (Keyboard.current.dKey.isPressed) input.x += 1f;
        if (Keyboard.current.aKey.isPressed) input.x -= 1f;
        input = Vector2.ClampMagnitude(input, 1f);

        Vector3 direction = transform.right * input.x + transform.forward * input.y;

        if (characterController.isGrounded)
        {
            verticalVelocity = -2f;
        }
        else
        {
            verticalVelocity += gravity * Time.deltaTime;
        }

        Vector3 movement = direction * moveSpeed;
        movement.y = verticalVelocity;
        characterController.Move(movement * Time.deltaTime);
    }
}
