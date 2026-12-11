using UnityEngine;
using UnityEngine.InputSystem;

public class CursorPrimeraPersona : MonoBehaviour
{
    [SerializeField] private InputActionReference capturar;
    [SerializeField] private InputActionReference liberar;

    private void OnEnable()
    {
        capturar.action.performed += Capturar;
        liberar.action.performed += Liberar;
        capturar.action.Enable();
        liberar.action.Enable();
    }

    private void OnDisable()
    {
        capturar.action.performed -= Capturar;
        liberar.action.performed -= Liberar;
        capturar.action.Disable();
        liberar.action.Disable();
        MostrarCursor();
    }

    private void Capturar(InputAction.CallbackContext contexto)
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Liberar(InputAction.CallbackContext contexto)
    {
        MostrarCursor();
    }

    private void OnApplicationFocus(bool enPrimerPlano)
    {
        if (!enPrimerPlano)
        {
            MostrarCursor();
        }
    }

    private static void MostrarCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
