using UnityEngine;

public class Player_ChangeEquipment : MonoBehaviour
{
    public Player_Combat combat;
    public Player_Bow bow;

    // Update is called once per frame
    void Update()
    {
        if (GameplayModal.IsOpen) return;
        if (Input.GetButtonDown("ChangeEquipment"))
        {
  
            bow.enabled = !bow.enabled;
        }
    }
}
