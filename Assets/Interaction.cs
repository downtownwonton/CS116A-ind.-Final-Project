using UnityEngine;

public class Interaction : MonoBehaviour
{
    public float Speed = 5;
    public Camera mainCamera;
    private float cameraZDistance;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        mainCamera = Camera.main;
        cameraZDistance = mainCamera.WorldToScreenPoint(transform.position).z;  
    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetMouseButton(0)) //Mouse left click
        {
            Debug.Log("Left Mouse Clicked");
            transform.eulerAngles += Speed * new Vector3(-Input.GetAxis("Mouse Y"), Input.GetAxis("Mouse X"), 0);
        }

        if (Input.GetMouseButton(1)) //Mouse right click
        {
            Debug.Log("Right Mouse Clicked");
            Vector3 screenPosition = new Vector3(Input.mousePosition.x, Input.mousePosition.y, cameraZDistance); //z axis added to screen point 
            Vector3 newWorldPosition = mainCamera.ScreenToWorldPoint(screenPosition); //Screen point converted to world point

            transform.position = newWorldPosition;
        }
    }
}
