using UnityEngine;

public class Main : MonoBehaviour
{
     public LLMUnity.LLMCharacter llmCharacter;
    public TMPro.TMP_InputField playerText;
    public TMPro.TMP_Text aiText;
    public UnityEngine.UI.Button submit;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
       submit.onClick.AddListener(OnSubmitButtonClick); 
    }

    private void HandleReply(string reply)
    {
        Debug.Log(reply);
        aiText.text = reply;
    }

    private async void OnSubmitButtonClick()
    {
        await llmCharacter.Chat(playerText.text, HandleReply); 
    }

    // Update is called once per frame
}
