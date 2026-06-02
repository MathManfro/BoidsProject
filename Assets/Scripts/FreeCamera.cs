using UnityEngine;
using UnityEngine.InputSystem; // Importa o novo sistema da Unity

public class FreeCamera : MonoBehaviour
{
    [Header("Configurações de Movimento")]
    public float moveSpeed = 15f;
    public float fastMoveSpeed = 50f;

    [Header("Configurações de Rotação")]
    public float lookSpeed = 0.1f; // Reduzido pois o novo sistema lê o delta do mouse de forma diferente
    private float rotationX = 0f;
    private float rotationY = 0f;

    void Start()
    {
        // Trava e esconde o cursor
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        Vector3 rot = transform.localRotation.eulerAngles;
        rotationX = rot.x;
        rotationY = rot.y;
    }

    void Update()
    {
        // Acessa os dispositivos atuais
        var keyboard = Keyboard.current;
        var mouse = Mouse.current;

        // Previne erros caso não haja teclado/mouse conectado
        if (keyboard == null || mouse == null) return;

        // Libera o cursor se apertar ESC
        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        // Retrava o cursor se clicar na tela
        if (mouse.leftButton.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        // Rotação com o Mouse
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 mouseDelta = mouse.delta.ReadValue();

            rotationY += mouseDelta.x * lookSpeed;
            rotationX -= mouseDelta.y * lookSpeed;
            rotationX = Mathf.Clamp(rotationX, -90f, 90f);

            transform.localRotation = Quaternion.Euler(rotationX, rotationY, 0f);
        }

        // Movimento
        float currentSpeed = keyboard.leftShiftKey.isPressed ? fastMoveSpeed : moveSpeed;

        float horizontal = 0f;
        float vertical = 0f;
        float upDown = 0f;

        if (keyboard.wKey.isPressed) vertical += 1f;
        if (keyboard.sKey.isPressed) vertical -= 1f;
        if (keyboard.dKey.isPressed) horizontal += 1f;
        if (keyboard.aKey.isPressed) horizontal -= 1f;

        if (keyboard.eKey.isPressed) upDown += 1f;
        if (keyboard.qKey.isPressed) upDown -= 1f;

        // Aplica o movimento na câmera
        Vector3 move = new Vector3(horizontal, upDown, vertical).normalized;
        transform.Translate(move * currentSpeed * Time.deltaTime, Space.Self);
    }
}