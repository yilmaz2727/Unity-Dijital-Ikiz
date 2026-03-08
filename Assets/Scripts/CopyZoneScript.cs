using UnityEngine;
using System.Collections;

public class CopyZone : MonoBehaviour
{
    // --- YENİ EKLENEN KISIM ---
    public enum ZoneType { Alis, Binis } // Alanın tipini belirler
    public ZoneType alanTipi;
    public string kagitTagi = "Paper"; // Etiketlediğin isim
    // --------------------------

    public AudioSource copySound;
    public GameObject paperPrefab;
    public Transform playerHandPoint;
    public Transform lookTarget;

    private bool isWorking = false;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") && !isWorking)
        {
            // Eğer alan "Alis" tipindeyse eski süreci başlat
            if (alanTipi == ZoneType.Alis)
            {
                StartCoroutine(CopyProcess(other.gameObject));
            }
            // Eğer alan "Binis" (Bırakma) tipindeyse yeni süreci başlat
            else if (alanTipi == ZoneType.Binis)
            {
                StartCoroutine(DropProcess(other.gameObject));
            }
        }
    }

    // --- MEVCUT ALMA SÜRECİ (Arkadaşının kodu) ---
    IEnumerator CopyProcess(GameObject player)
    {
        isWorking = true;
        player.transform.LookAt(lookTarget);
        Animator anim = player.GetComponent<Animator>();
        if (anim != null) anim.SetBool("isCopying", true);

        copySound.Play();
        yield return new WaitForSeconds(2f);

        GameObject paper = Instantiate(paperPrefab, playerHandPoint.position, playerHandPoint.rotation);
        paper.transform.SetParent(playerHandPoint);
        paper.tag = "Paper"; // Kağıdı otomatik etiketle

        if (anim != null) anim.SetBool("isCopying", false);
        isWorking = false;
    }

    // --- YENİ BIRAKMA SÜRECİ ---
    IEnumerator DropProcess(GameObject player)
    {
        // Elinde kağıt var mı kontrol et
        Transform hand = playerHandPoint;
        GameObject heldPaper = null;

        // El tutma noktasındaki çocukları kontrol et
        for (int i = 0; i < hand.childCount; i++)
        {
            if (hand.GetChild(i).CompareTag(kagitTagi))
            {
                heldPaper = hand.GetChild(i).gameObject;
                break;
            }
        }

        // Eğer elinde kağıt varsa işlemi başlat
        if (heldPaper != null)
        {
            isWorking = true;
            player.transform.LookAt(lookTarget);

            Animator anim = player.GetComponent<Animator>();
            if (anim != null) anim.SetBool("isCopying", true); // Aynı animasyon oynasın

            if (copySound != null) copySound.Play(); // Bırakma sesi (isteğe bağlı)

            yield return new WaitForSeconds(2f); // Bekleme süresi

            Destroy(heldPaper); // Kağıdı yok et (veya masaya bırakma kodunu buraya yaz)

            if (anim != null) anim.SetBool("isCopying", false);
            isWorking = false;
            Debug.Log("Kağıt masaya bırakıldı!");
        }
    }
}