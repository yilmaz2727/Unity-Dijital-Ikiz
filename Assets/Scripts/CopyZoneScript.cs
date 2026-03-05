using UnityEngine;
using System.Collections;

public class CopyZone : MonoBehaviour
{
    public AudioSource copySound;
    public GameObject paperPrefab;
    public Transform playerHandPoint;
    public Transform lookTarget;

    private bool isWorking = false;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") && !isWorking)
        {
            StartCoroutine(CopyProcess(other.gameObject));
        }
    }
    void Start()
    {
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return;

        var anim = player.GetComponent<Animator>();
        if (anim != null) anim.SetBool("isCopying", false);
    }



    IEnumerator CopyProcess(GameObject player)
    {
        isWorking = true;

  

        // Fotokopiye dön
        player.transform.LookAt(lookTarget);

        // 🎬 Animasyonu başlats
        Animator anim = player.GetComponent<Animator>();
        if (anim != null)
            anim.SetBool("isCopying", true);

        // 🔊 Ses
        copySound.Play();

        yield return new WaitForSeconds(2f);

        // 📄 Kağıt ver
        GameObject paper = Instantiate(paperPrefab, playerHandPoint.position, playerHandPoint.rotation);
        paper.transform.SetParent(playerHandPoint);

        // Animasyonu kapat
        if (anim != null)
            anim.SetBool("isCopying", false);

     

        isWorking = false;
    }
}
