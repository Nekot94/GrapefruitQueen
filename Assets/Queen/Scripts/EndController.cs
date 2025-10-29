using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering.Universal.Internal;

namespace Queen
{
    /// <summary>
    /// Действия в конце
    /// </summary>
    public class EndController : MonoBehaviour
    {
        [Header("Objects")]
        [SerializeField] private GameObject[] disabledObjects;
        [SerializeField] private GameObject[] enabledObjects;
        [SerializeField] private Material skybox;


        [Header("Controller")]
        [SerializeField] private DeformationEventManager manager;

        [Header("Sound Effects")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip clip;

        /// <summary>
        ///  Подписываемся на ивент финала
        /// </summary>
        private void Start()
        {
            manager.onFinal.AddListener(() => FinalActions());
        }

        /// <summary>
        /// Делаем финальные действия 
        /// </summary>
        public void FinalActions()
        {
            RenderSettings.skybox = skybox;

            foreach (var obj in disabledObjects)
                obj.SetActive(false);

            foreach (var obj in enabledObjects)
                obj.SetActive(true);

            if (audioSource != null && clip != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }

    }
}
