using UnityEngine;
using UnityEngine.InputSystem;

public class Script_Moves : MonoBehaviour
{

    [Header("InputSystem")]
    [SerializeField] InputActionReference moveValues;
    [SerializeField] InputActionReference mLook;


    [Header("Camera")]
    [SerializeField] Transform camera;

    [Header("Speeds")]
    [SerializeField] float speed = 0.5f;
    [SerializeField] float rotSpeed = 0.5f;
    [SerializeField] float gravity = -9.8f;

    [Header("AudioClips")]
    [SerializeField] AudioClip steps;
    [SerializeField] AudioClip scream;

    CharacterController characterController;
    AudioSource audioS;

    Vector2 moveTo;
    Vector2 mLookV;
    float verticalVelocity;
    Enemy tag;
    float cameraRot = 0f;

    private void Start()
    {
        tag = new Enemy();
        characterController = GetComponent<CharacterController>();
        audioS = GetComponent<AudioSource>();
    }

    private void OnEnable()
    {
        moveValues.action.Enable();
        mLook.action.Enable();
        moveValues.action.performed += MoveAction;
        moveValues.action.canceled += StopPlayer;
        mLook.action.performed += MouseMotion;
        mLook.action.canceled += MouseStop;
    }

    private void MouseMotion(InputAction.CallbackContext obj) {
        mLookV = mLook.action.ReadValue<Vector2>();
    }

    private void MouseStop(InputAction.CallbackContext obj) {
        mLookV = Vector2.zero;
    }
    private void MoveAction(InputAction.CallbackContext obj)
    {
        moveTo = moveValues.action.ReadValue<Vector2>();
    }

    private void StopPlayer(InputAction.CallbackContext obj) {
        moveTo = Vector2.zero;
        if (audioS.isPlaying && audioS.clip == steps) { 
            audioS.Stop();
        }
    }

    private void OnDisable()
    {
        moveValues.action.Disable();
        mLook.action.Disable();
        moveValues.action.performed -= MoveAction;
        moveValues.action.canceled -= StopPlayer;
        mLook.action.canceled -= MouseStop;
        mLook.action.performed -= MouseMotion;
    }

    void RotatePlayer() { 
        float mouseX = mLookV.x * rotSpeed;
        float mouseY = mLookV.y * rotSpeed;

        transform.Rotate(Vector3.up * mouseX);

        cameraRot -= mouseY;

        cameraRot = Mathf.Clamp(cameraRot, -75f, 75f);
        camera.localRotation = Quaternion.Euler(cameraRot, 0, 0);
    }

    void Update()
    {
        RotatePlayer();
        if (moveTo != Vector2.zero) {
            Vector3 direction =
             transform.right * moveTo.x +
             transform.forward * moveTo.y;

            if (characterController.isGrounded && verticalVelocity < 0) {
                verticalVelocity = -2f;
            }

            verticalVelocity += gravity * Time.deltaTime;

            Vector3 finalMove = direction * speed + Vector3.up * verticalVelocity;
            if (!audioS.isPlaying) {
                audioS.clip = steps;
                audioS.Play();
            }
            characterController.Move( finalMove * Time.deltaTime);
        }
    }
}

public class Enemy {
    public string Name;
    public int Level;
    public float Life; 
}
