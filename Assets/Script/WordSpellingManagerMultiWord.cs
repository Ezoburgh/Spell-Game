using UnityEngine;
using Vuforia;
using System.Collections.Generic;
using System.Linq;

// Script ini menangani logika permainan ejaan Augmented Reality untuk beberapa kata.
// Ini akan memantau beberapa kelompok Image Target dan mengaktifkan objek 3D
// yang sesuai ketika semua target dalam satu kelompok terdeteksi secara bersamaan.

public class WordSpellingManagerMultiWord : MonoBehaviour
{
    // Struktur data untuk menyimpan informasi setiap kata.
    [System.Serializable]
    public class WordData
    {
        public string word;
        public GameObject objectToShow;
        public Animator objectAnimator;
        public string showAnimationTriggerName = "Show";
        public string hideAnimationTriggerName = "Hide";
        public List<ObserverBehaviour> imageTargets = new List<ObserverBehaviour>();
    }

    // Daftar semua kata yang akan dilacak.
    public List<WordData> wordList = new List<WordData>();

    private void Start()
    {
        Debug.Log("WordSpellingManagerMultiWord.cs: Skrip berhasil dimulai.");

        // Inisialisasi setiap objek di daftar kata.
        foreach (var wordData in wordList)
        {
            if (wordData.objectToShow != null)
            {
                wordData.objectToShow.SetActive(false);
            }

            if (wordData.imageTargets.Count == 0)
            {
                Debug.LogError($"WordSpellingManagerMultiWord.cs: Kata '{wordData.word}' tidak memiliki Image Target! Tambahkan ke slot di Inspector.");
            }
            else
            {
                Debug.Log($"WordSpellingManagerMultiWord.cs: Ditemukan {wordData.imageTargets.Count} Image Target untuk kata '{wordData.word}'.");
                foreach (var target in wordData.imageTargets)
                {
                    if (target != null)
                    {
                        target.OnTargetStatusChanged += (behaviour, status) => OnTargetStatusChanged(wordData, behaviour, status);
                    }
                }
            }
        }
    }

    private void OnTargetStatusChanged(WordData wordData, ObserverBehaviour behaviour, TargetStatus status)
    {
        bool isCurrentlyTracked = status.Status == Status.TRACKED || status.Status == Status.EXTENDED_TRACKED;
        
        Debug.Log($"Status target '{behaviour.TargetName}' untuk kata '{wordData.word}' berubah menjadi {status.Status}. Terdeteksi: {isCurrentlyTracked}");

        // Periksa apakah semua target untuk kata ini terdeteksi.
        CheckForWordCompletion(wordData);
    }

    private void CheckForWordCompletion(WordData wordData)
    {
        // Hitung berapa banyak target untuk kata ini yang sedang terdeteksi.
        int targetsTrackedCount = wordData.imageTargets.Count(target => 
            target != null && (target.TargetStatus.Status == Status.TRACKED || target.TargetStatus.Status == Status.EXTENDED_TRACKED));
        
        bool allTargetsFound = targetsTrackedCount == wordData.imageTargets.Count;

        Debug.Log($"Kata '{wordData.word}': Saat ini ada {targetsTrackedCount} dari {wordData.imageTargets.Count} target yang terdeteksi.");

        if (allTargetsFound)
        {
            if (wordData.objectToShow != null && !wordData.objectToShow.activeSelf)
            {
                Debug.Log($"Kata '{wordData.word}' berhasil dieja! Menampilkan objek '{wordData.objectToShow.name}'.");
                
                // Menjadikan objek 3D sebagai anak dari Image Target pertama yang terdeteksi.
                // Ini memastikan objek muncul di lokasi yang benar dan mengikuti pergerakan target.
                var firstDetectedTarget = wordData.imageTargets.FirstOrDefault();
                if (firstDetectedTarget != null)
                {
                    wordData.objectToShow.transform.parent = firstDetectedTarget.transform;
                    wordData.objectToShow.transform.localPosition = Vector3.zero;
                    
                    // Memutar objek sebesar 180 derajat pada sumbu Y agar menghadap ke arah yang benar.
                    wordData.objectToShow.transform.localRotation = Quaternion.Euler(0, 180, 0);
                }
                
                wordData.objectToShow.SetActive(true);

                // Memicu animasi "Show" jika Animator ada.
                if (wordData.objectAnimator != null)
                {
                    wordData.objectAnimator.SetTrigger(wordData.showAnimationTriggerName);
                }
            }
        }
        else
        {
            if (wordData.objectToShow != null && wordData.objectToShow.activeSelf)
            {
                Debug.Log($"Kata '{wordData.word}' tidak lengkap. Menyembunyikan objek '{wordData.objectToShow.name}'.");

                // Memicu animasi "Hide" jika Animator ada sebelum menonaktifkan objek.
                if (wordData.objectAnimator != null)
                {
                    wordData.objectAnimator.SetTrigger(wordData.hideAnimationTriggerName);
                }
                
                // Menonaktifkan objek 3D jika ada target yang hilang.
                wordData.objectToShow.SetActive(false);
                
                // Lepaskan objek dari parent-nya.
                wordData.objectToShow.transform.parent = null;
            }
        }
    }
}
