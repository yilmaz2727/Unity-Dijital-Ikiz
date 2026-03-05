using UnityEngine;
using TMPro;

public class PlayerExtinguisher : MonoBehaviour
{

    [Header("UI")]
    public GameObject pickupButton;          // Canvas > Button objesi
    public TMP_Text pickupButtonText;        // Button > Text (TMP)

    [Header("Pickup")]
    public Transform elTutmaNoktasi;         // karakter el noktası
    public float pickupRadius = 1.5f;        // pickup mesafesi
    public LayerMask tupLayer;               // sadece tüp layer’ı

    [Header("Spray")]
    public Transform sprayPoint;             // köpüğün çıkış noktası (mavi ok ileri bakmalı)
    public float sondurmeGucu = 10f;         // saniyede ne kadar söndürsün
    public float maxAimDistance = 200f;      // screen ray max
    public float extinguishRange = 20f;      // söndürme menzili
    public LayerMask fireLayer;              // sadece ateş layer’ı

    [Header("Debug")]
    public GameObject eldekiTup;

    private ParticleSystem tupKopugu;
    private bool tupElimde;
    private Camera cam;

    // UI spray butonu için basılı tutma (opsiyonel)
    private bool sprayButtonHeld = false;

    void Awake()
    {
        cam = Camera.main;
    }

    void Start()
    {
        // Oyuna başlarken buton kapalı olsun (istersen kaldır)
        if (pickupButton != null)
            pickupButton.SetActive(false);

        UpdatePickupButtonUI();
    }

    void Update()
    {
        if (cam == null) cam = Camera.main;

        // ✅ Buton görünürlüğü + yazı AL/BIRAK
        UpdatePickupButtonUI();

#if UNITY_EDITOR || UNITY_STANDALONE
        // PC’de test: E ile aynı işlemi yap
        if (Input.GetKeyDown(KeyCode.E))
            OnPickupButton();
#endif

        // elde değilse sıkma yok
        if (!tupElimde) return;

        // Mobil/PC sıkma kontrolü
        bool sprayPressed = IsSprayPressed(out Vector2 screenPos);

        if (sprayPressed)
            ShootExtinguisher(screenPos);
        else
            StopSprayIfPlaying();
    }

    // ----------------------------------------------------
    // ✅ UI Button OnClick buraya bağla (Tek buton: AL/BIRAK)
    // ----------------------------------------------------
    public void OnPickupButton()
    {
        if (!tupElimde)
            TryPickupNearestTube();
        else
            DropTube();

        // state değişti, UI güncelle
        UpdatePickupButtonUI();
    }

    // ----------------------------------------------------
    // ✅ Opsiyonel: UI Spray butonu (basılı tutmak için)
    // EventTrigger ile:
    // PointerDown => OnSprayDown()
    // PointerUp   => OnSprayUp()
    // ----------------------------------------------------
    public void OnSprayDown() => sprayButtonHeld = true;
    public void OnSprayUp() => sprayButtonHeld = false;

    // ✅ AL butonu: sadece yakında tüp varsa görünsün,
    // tüp elindeyken de görünsün ve BIRAK yazsın.
    void UpdatePickupButtonUI()
    {
        if (pickupButton == null) return;

        if (tupElimde)
        {
            if (!pickupButton.activeSelf) pickupButton.SetActive(true);
            if (pickupButtonText != null) pickupButtonText.text = "BIRAK";
            return;
        }

        bool hasTubeNearby = Physics.CheckSphere(transform.position, pickupRadius, tupLayer);

        if (pickupButton.activeSelf != hasTubeNearby)
            pickupButton.SetActive(hasTubeNearby);

        if (pickupButtonText != null)
            pickupButtonText.text = "AL";
    }

    // Mobilde dokunma mı, spray butonu mu, PC mouse mu?
    bool IsSprayPressed(out Vector2 screenPos)
    {
        // default aim ekran ortası
        screenPos = new Vector2(Screen.width / 2f, Screen.height / 2f);

        // 1) UI spray butonu basılıysa
        if (sprayButtonHeld)
            return true;

#if UNITY_ANDROID || UNITY_IOS
        // 2) Ekrana dokunma: basılıyken sık
        if (Input.touchCount > 0)
        {
            Touch t = Input.GetTouch(0);
            screenPos = t.position;

            return (t.phase == TouchPhase.Began ||
                    t.phase == TouchPhase.Moved ||
                    t.phase == TouchPhase.Stationary);
        }
        return false;
#else
        // 3) PC: sol tık basılıyken sık
        screenPos = Input.mousePosition;
        return Input.GetMouseButton(0);
#endif
    }

    void TryPickupNearestTube()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, pickupRadius, tupLayer);
        if (hits == null || hits.Length == 0) return;

        // En yakını seç
        Collider best = hits[0];
        float bestD = Vector3.Distance(transform.position, best.transform.position);

        for (int i = 1; i < hits.Length; i++)
        {
            float d = Vector3.Distance(transform.position, hits[i].transform.position);
            if (d < bestD)
            {
                bestD = d;
                best = hits[i];
            }
        }

        TupuElineAl(best.gameObject);
    }

    void TupuElineAl(GameObject tup)
    {
        tupElimde = true;
        eldekiTup = tup;

        // Rigidbody varsa fizik kapat
        Rigidbody rb = tup.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        // collider kapat (eldeyken takılmasın)
        Collider col = tup.GetComponent<Collider>();
        if (col != null) col.enabled = false;

        // ele parentla
        tup.transform.SetParent(elTutmaNoktasi);
        tup.transform.localPosition = Vector3.zero;
        tup.transform.localRotation = Quaternion.identity;

        // köpük particle bul
        tupKopugu = tup.GetComponentInChildren<ParticleSystem>(true);

        // sprayPoint boşsa tüpten bulmaya çalış
        if (sprayPoint == null && tupKopugu != null)
            sprayPoint = tupKopugu.transform;
    }

    void DropTube()
    {
        if (eldekiTup == null) return;

        // köpüğü kapat
        StopSpray();

        // parent kaldır
        eldekiTup.transform.SetParent(null);

        // karakterin önüne bırak
        Vector3 dropPos = transform.position + transform.forward * 0.8f + Vector3.up * 0.5f;
        eldekiTup.transform.position = dropPos;

        // collider aç
        Collider col = eldekiTup.GetComponent<Collider>();
        if (col != null) col.enabled = true;

        // rigidbody geri aç
        Rigidbody rb = eldekiTup.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = false;
            rb.useGravity = true;

            // hafif öne it
            rb.velocity = transform.forward * 1.5f;
            rb.angularVelocity = Vector3.zero;
        }

        // state reset
        tupElimde = false;
        tupKopugu = null;
        eldekiTup = null;
    }

    void ShootExtinguisher(Vector2 aimScreenPos)
    {
        if (tupKopugu == null || sprayPoint == null || cam == null) return;

        // Köpük play
        if (!tupKopugu.isPlaying)
            tupKopugu.Play();

        // Ekrandaki hedefe ray
        Ray ray = cam.ScreenPointToRay(aimScreenPos);
        RaycastHit hit;

        Vector3 hedefNokta;
        if (Physics.Raycast(ray, out hit, maxAimDistance))
            hedefNokta = hit.point;
        else
            hedefNokta = ray.GetPoint(50f);

        // SprayPoint’i hedefe döndür
        sprayPoint.LookAt(hedefNokta);

        // Ateşi söndür
        if (Physics.Raycast(sprayPoint.position, sprayPoint.forward, out hit, extinguishRange, fireLayer))
        {
            FireHealth ates = hit.collider.GetComponentInParent<FireHealth>();
            if (ates != null)
                ates.ExtinguishFire(sondurmeGucu * Time.deltaTime);
        }

        Debug.DrawRay(sprayPoint.position, sprayPoint.forward * extinguishRange, Color.white);
    }

    void StopSpray()
    {
        if (tupKopugu != null)
            tupKopugu.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    void StopSprayIfPlaying()
    {
        if (tupKopugu != null && tupKopugu.isPlaying)
            tupKopugu.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, pickupRadius);
    }
}
