using UnityEngine;
using Vuforia;
using System.Collections.Generic;
using System.Linq;

public class WordSpellingManager : MonoBehaviour
{
    // Objek 3D yang akan ditampilkan saat kata terdeteksi.
    public GameObject objectToShow;

    // Animator pada objek 3D untuk mengontrol animasi.
    public Animator objectAnimator;

    // Nama trigger untuk memulai animasi saat kata terdeteksi.
    public string showAnimationTriggerName = "Show"; // Sesuaikan dengan nama trigger di Animator Controller Anda.

    // Nama trigger untuk menghentikan animasi saat kata hilang.
    public string hideAnimationTriggerName = "Hide"; // Sesuaikan dengan nama trigger di Animator Controller Anda.

    // Daftar semua Image Target yang membentuk kata.
    public List<ObserverBehaviour> imageTargets = new List<ObserverBehaviour>();

    // Variabel untuk melacak status deteksi setiap target.
    private Dictionary<string, bool> targetTrackingStatus = new Dictionary<string, bool>();

    // Nama target yang telah terdeteksi.
    private HashSet<string> detectedTargets = new HashSet<string>();
    
    // Objek Image Target yang pertama kali terdeteksi, untuk menempelkan objek 3D.
    private ObserverBehaviour firstDetectedTarget;

    private void Start()
    {
        // Debug: Pastikan skrip telah dimuat dengan benar.
        Debug.Log("WordSpellingManager.cs: Skrip berhasil dimulai.");

        // Pastikan objek yang akan ditampilkan dinonaktifkan di awal.
        if (objectToShow != null)
        {
            objectToShow.SetActive(false);
        }

        // Inisialisasi status pelacakan untuk setiap target.
        if (imageTargets.Count == 0)
        {
            Debug.LogError("WordSpellingManager.cs: Tidak ada Image Target yang terhubung! Silakan tambahkan Image Target ke slot di Inspector.");
        }
        else
        {
            Debug.Log($"WordSpellingManager.cs: Ditemukan {imageTargets.Count} Image Target untuk dilacak.");
            foreach (var target in imageTargets)
            {
                // Tambahkan nama target ke dictionary dan set status awalnya false.
                targetTrackingStatus.Add(target.TargetName, false);
                
                // Tambahkan event listener untuk event deteksi target.
                target.OnTargetStatusChanged += OnTargetStatusChanged;
            }
        }
    }
    
    private void FixedUpdate()
    {
        // Jika objek 3D aktif dan ada target yang terdeteksi,
        // pastikan posisinya selalu disesuaikan agar tetap menempel pada target.
        if (objectToShow != null && objectToShow.activeSelf && firstDetectedTarget != null)
        {
            // Menempelkan objek 3D ke posisi target yang dilacak.
            objectToShow.transform.position = firstDetectedTarget.transform.position;
            objectToShow.transform.rotation = firstDetectedTarget.transform.rotation;
        }
    }

    private void OnDestroy()
    {
        // Hapus event listener saat objek dihancurkan untuk menghindari memory leak.
        foreach (var target in imageTargets)
        {
            if (target != null)
            {
                target.OnTargetStatusChanged -= OnTargetStatusChanged;
            }
        }
    }

    // Fungsi ini dipanggil setiap kali status deteksi target berubah.
    private void OnTargetStatusChanged(ObserverBehaviour behaviour, TargetStatus status)
    {
        string targetName = behaviour.TargetName;
        bool isCurrentlyTracked = status.Status == Status.TRACKED || status.Status == Status.EXTENDED_TRACKED;
        
        // Debug: Log setiap kali status target berubah.
        Debug.Log($"WordSpellingManager.cs: Status target '{targetName}' berubah menjadi {status.Status}. Terdeteksi: {isCurrentlyTracked}");

        // Perbarui status pelacakan untuk target ini.
        if (targetTrackingStatus.ContainsKey(targetName))
        {
            targetTrackingStatus[targetName] = isCurrentlyTracked;
        }
        
        // Jika target terdeteksi, tambahkan ke detectedTargets.
        if (isCurrentlyTracked)
        {
            detectedTargets.Add(targetName);
        }
        else
        {
            // Jika target hilang, hapus dari detectedTargets.
            detectedTargets.Remove(targetName);
        }

        // Periksa apakah semua target yang diperlukan sudah terdeteksi.
        CheckForWordCompletion();
    }

    // Fungsi ini memeriksa apakah semua huruf untuk kata "KUDA" telah ditemukan.
    private void CheckForWordCompletion()
    {
        bool allTargetsFound = detectedTargets.Count == imageTargets.Count;

        // Debug: Log status deteksi saat ini.
        Debug.Log($"WordSpellingManager.cs: Saat ini ada {detectedTargets.Count} dari {imageTargets.Count} target yang terdeteksi. Daftar target yang terdeteksi: {string.Join(", ", detectedTargets)}");

        if (allTargetsFound)
        {
            if (objectToShow != null && !objectToShow.activeSelf)
            {
                Debug.Log("Kata 'KUDA' berhasil dieja! Menampilkan objek...");
                
                // Cari Image Target pertama yang terdeteksi untuk menjadi patokan posisi.
                firstDetectedTarget = imageTargets.FirstOrDefault(t => t.TargetName == detectedTargets.FirstOrDefault());
                
                // Aktifkan objek 3D dan atur posisinya.
                if (objectToShow.GetComponent<Rigidbody>() != null)
                {
                    objectToShow.GetComponent<Rigidbody>().isKinematic = true;
                }
                
                objectToShow.transform.parent = firstDetectedTarget.transform;
                objectToShow.transform.localPosition = new Vector3(0, 0, 0);
                objectToShow.transform.localRotation = Quaternion.identity;
                objectToShow.SetActive(true);

                // Memicu animasi "Show" jika Animator ada.
                if (objectAnimator != null)
                {
                    objectAnimator.SetTrigger(showAnimationTriggerName);
                }
            }
        }
        else
        {
            if (objectToShow != null && objectToShow.activeSelf)
            {
                Debug.Log("Kata 'KUDA' tidak lengkap. Menyembunyikan objek...");
                
                // Menonaktifkan objek 3D jika ada target yang hilang.
                objectToShow.SetActive(false);
                
                // Memicu animasi "Hide" jika Animator ada sebelum menonaktifkan objek.
                if (objectAnimator != null)
                {
                    objectAnimator.SetTrigger(hideAnimationTriggerName);
                }

                // Lepaskan objek dari parent-nya untuk menjaga hierarki scene tetap bersih.
                objectToShow.transform.parent = null;
                
                // Atur kembali Rigidbody jika ada.
                if (objectToShow.GetComponent<Rigidbody>() != null)
                {
                    objectToShow.GetComponent<Rigidbody>().isKinematic = false;
                }
            }
        }
    }
}
