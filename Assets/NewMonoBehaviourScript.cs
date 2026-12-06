using UnityEngine;
using UnityEngine.InputSystem;

public class NewMonoBehaviourScript : MonoBehaviour
{

private CharacterController controller;
private Vector2 moveInput;
private Vector3 moveVelocity;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        controller = GetComponent<CharacterController>();
    }

    public void OnMove(InputAction.CallbackContext context)
    {
        moveInput = context.ReadValue<Vector2>();
        Debug.Log($"Move Input: {moveInput}");
    }

    // Update is called once per frame
    void Update()
    {
        moveVelocity = new Vector3(moveInput.x, 0, moveInput.y);
        controller.Move(moveVelocity * Time.deltaTime);

    }
}
