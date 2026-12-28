using SeventhFloor;
using UnityEngine;
using UnityEngine.UI;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    public float walkSpeed = 3.5f;
    public float runSpeed = 6f; 
    public float mouseSensitivity = 2f;
    public float gravity = -9.81f; 
    
    [Header("Stamina Settings")]
    public float maxStamina = 100f;
    [Tooltip("Lama lari dari stamina penuh sampai habis, dalam detik")] public float sprintSeconds = 6f;
    public float staminaRegen = 10f; 
    public Slider staminaBar; 
    
    [Header("Audio Langkah Kaki")]
    public AudioSource footstepSource; 
    public AudioClip footstepClip;     

    private bool isExhausted = false; 
    private float currentStamina;
    private CharacterController controller;
    private Transform cameraTransform;
    private float verticalRotation = 0f;
    private Image staminaFillImage; 
    private Vector3 velocity; 
    private float nextStepNoise;

    /// <summary>Pemain tidak bisa bergerak atau menoleh, misalnya saat transisi.</summary>
    public bool Frozen { get; set; }

    /// <summary>Pengali kecepatan untuk mode developer; di atas 1 juga tidak pernah lelah.</summary>
    public float Boost { get; set; } = 1f;

    /// <summary>Pemain berada di dalam loker; gerakannya diatur PlayerHiding.</summary>
    public bool Hidden { get; set; }

    void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    /// <summary>Memindahkan pemain; posisi yang diberikan adalah titik di lantai.</summary>
    public void Teleport(Vector3 floorPosition, Quaternion rotation)
    {
        controller.enabled = false;
        float feet = controller.height * 0.5f - controller.center.y + controller.skinWidth;
        transform.SetPositionAndRotation(floorPosition + Vector3.up * feet, rotation);
        controller.enabled = true;
        velocity = Vector3.zero;
        verticalRotation = 0f;
        GetComponentInChildren<Camera>().transform.localRotation = Quaternion.identity;
    }

    /// <summary>Memalingkan pandangan dari luar, misalnya saat Angel menangkap pemain.</summary>
    public void Look(Quaternion direction)
    {
        var angles = direction.eulerAngles;
        verticalRotation = Mathf.Clamp(Mathf.DeltaAngle(0f, angles.x), -90f, 90f);
        transform.rotation = Quaternion.Euler(0f, angles.y, 0f);
        GetComponentInChildren<Camera>().transform.localRotation = Quaternion.Euler(verticalRotation, 0f, 0f);
    }

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked; 
        cameraTransform = GetComponentInChildren<Camera>().transform;
        
        currentStamina = maxStamina;
        if (staminaBar != null)
        {
            staminaBar.maxValue = maxStamina;
            staminaBar.value = currentStamina;
            if (staminaBar.fillRect != null)
                staminaFillImage = staminaBar.fillRect.GetComponent<Image>();
        }

        if (footstepSource == null) footstepSource = GetComponent<AudioSource>();
        if (footstepSource != null && footstepClip != null)
        {
            footstepSource.clip = footstepClip;
            footstepSource.loop = true; 
            footstepSource.Stop();      
        }
    }

    void Update()
    {
        if (Frozen || Hidden)
        {
            if (footstepSource != null && footstepSource.isPlaying) footstepSource.Stop();
            if (Hidden && !Frozen) { RestoreStamina(); ShowStamina(); }
            return;
        }

        float look = mouseSensitivity * GameSettings.Mouse;
        float mouseX = Input.GetAxis("Mouse X") * look;
        float mouseY = Input.GetAxis("Mouse Y") * look;
        verticalRotation -= mouseY;
        verticalRotation = Mathf.Clamp(verticalRotation, -90f, 90f);
        cameraTransform.localRotation = Quaternion.Euler(verticalRotation, 0f, 0f);
        transform.Rotate(Vector3.up * mouseX);

        float x = Input.GetAxis("Horizontal"); 
        float z = Input.GetAxis("Vertical"); 
        bool isMoving = (x != 0 || z != 0);
        bool isRunningInput = Input.GetKey(KeyCode.LeftShift);
        bool canRun = currentStamina > 0 && !isExhausted; 
        bool isSprinting = isMoving && isRunningInput && canRun;
        float currentSpeed = (isSprinting ? runSpeed : walkSpeed) * Boost;

        // Dibatasi supaya berjalan miring tidak lebih cepat.
        Vector3 move = Vector3.ClampMagnitude(transform.right * x + transform.forward * z, 1f);
        move *= currentSpeed; 

        if (controller.isGrounded && velocity.y < 0) velocity.y = -2f; 
        velocity.y += gravity * Time.deltaTime;
        move.y = velocity.y; 
        controller.Move(move * Time.deltaTime);

        if (isSprinting)
        {
            if (Boost <= 1f) currentStamina -= maxStamina / sprintSeconds * Time.deltaTime;
            if (currentStamina <= 0) { currentStamina = 0; isExhausted = true; }
        }
        else RestoreStamina();

        if (isMoving && controller.isGrounded && Time.time >= nextStepNoise)
        {
            nextStepNoise = Time.time + 0.35f;
            Noise.Emit(transform.position, isSprinting ? Noise.Run : Noise.Walk);
        }

        ShowStamina();

        if (footstepSource != null && footstepClip != null)
        {
            if (isMoving && controller.isGrounded)
            {
                if (!footstepSource.isPlaying) footstepSource.Play();
                footstepSource.pitch = isSprinting ? 1.5f : 1.0f;
            }
            else { if (footstepSource.isPlaying) footstepSource.Stop(); }
        }
    }

    void RestoreStamina()
    {
        currentStamina = Mathf.Min(maxStamina, currentStamina + staminaRegen * Time.deltaTime);
        if (isExhausted && currentStamina > maxStamina * 0.25f) isExhausted = false;
    }

    void ShowStamina()
    {
        if (staminaBar == null) return;
        staminaBar.value = currentStamina;
        if (staminaFillImage != null) staminaFillImage.color = isExhausted ? new Color(0.85f, 0.2f, 0.15f) : new Color(0.9f, 0.87f, 0.81f);
    }
}
