using System.Collections;
using UnityEngine;
using UnityEngine.TextCore.Text;

namespace LowPolyCartoonCharacterCollection1
{
    public class CharacterSelectionController : MonoBehaviour
    {
        [SerializeField] private GameObject[] characters;
        [SerializeField] private GameObject[] characterUIs;

    [Header("Orthographic Camera Size")]
        [SerializeField] private Camera cameraComponent;
        [SerializeField] private float[] characterCameraSizes;
        [SerializeField] private float cameraSizeChangeDuration = 0.5f;

        [Header("Camera Transform Per Character")]
        [SerializeField] private Transform[] characterCameraTransforms;

        private Coroutine cameraSizeCoroutine;

        private int currentIndex = 0;
        private Animator currentAnimator;

        [SerializeField] private float switchDelay = 0.5f;
        private bool isSwitching = false;

        void Start()
        {
            if (cameraComponent == null)
                cameraComponent = Camera.main;

            ShowCharacter(currentIndex);
        }

        void ShowCharacter(int index)
        {
            if (characters == null || characters.Length == 0)
                return;

            index = Mathf.Clamp(index, 0, characters.Length - 1);

            for (int i = 0; i < characters.Length; i++)
            {
                if (characters[i] != null)
                    characters[i].SetActive(i == index);

                if (characterUIs != null &&
                    characterUIs.Length > i &&
                    characterUIs[i] != null)
                {
                    characterUIs[i].SetActive(i == index);
                }
            }

            if (characters[index] != null)
                currentAnimator = characters[index].GetComponent<Animator>();
            else
                currentAnimator = null;

            // Change Camera Size
            if (cameraComponent != null &&
                cameraComponent.orthographic &&
                characterCameraSizes != null &&
                characterCameraSizes.Length > index &&
                characterCameraSizes[index] > 0f)
            {
                if (cameraSizeCoroutine != null)
                    StopCoroutine(cameraSizeCoroutine);

                Transform targetCameraTransform = null;

                if (characterCameraTransforms != null &&
                    characterCameraTransforms.Length > index)
                {
                    targetCameraTransform = characterCameraTransforms[index];
                }

                cameraSizeCoroutine = StartCoroutine(
                    ChangeCamera(
                        characterCameraSizes[index],
                        targetCameraTransform
                    )
                );
            }
            else
            {
                // Change only Camera Transform if no camera size is assigned
                if (characterCameraTransforms != null &&
                    characterCameraTransforms.Length > index &&
                    characterCameraTransforms[index] != null)
                {
                    if (cameraSizeCoroutine != null)
                        StopCoroutine(cameraSizeCoroutine);

                    cameraSizeCoroutine = StartCoroutine(
                        ChangeCamera(
                            -1f,
                            characterCameraTransforms[index]
                        )
                    );
                }
            }
        }

        IEnumerator ChangeCamera(float targetSize, Transform targetTransform)
        {
            float startSize = cameraComponent.orthographicSize;
            Vector3 startPosition = cameraComponent.transform.position;
            Quaternion startRotation = cameraComponent.transform.rotation;

            float elapsed = 0f;

            bool changeSize = targetSize > 0f;
            bool changeTransform = targetTransform != null;

            if (cameraSizeChangeDuration <= 0f)
            {
                if (changeSize)
                    cameraComponent.orthographicSize = targetSize;

                if (changeTransform)
                {
                    cameraComponent.transform.position =
                        targetTransform.position;

                    cameraComponent.transform.rotation =
                        targetTransform.rotation;
                }

                cameraSizeCoroutine = null;
                yield break;
            }

            while (elapsed < cameraSizeChangeDuration)
            {
                elapsed += Time.deltaTime;

                float t = Mathf.Clamp01(
                    elapsed / cameraSizeChangeDuration
                );

                t = t * t * (3f - 2f * t);

                // Change Orthographic Size
                if (changeSize)
                {
                    cameraComponent.orthographicSize =
                        Mathf.Lerp(startSize, targetSize, t);
                }

                // Change Camera Position & Rotation
                if (changeTransform)
                {
                    cameraComponent.transform.position =
                        Vector3.Lerp(
                            startPosition,
                            targetTransform.position,
                            t
                        );

                    cameraComponent.transform.rotation =
                        Quaternion.Slerp(
                            startRotation,
                            targetTransform.rotation,
                            t
                        );
                }

                yield return null;
            }

            if (changeSize)
                cameraComponent.orthographicSize = targetSize;

            if (changeTransform)
            {
                cameraComponent.transform.position =
                    targetTransform.position;

                cameraComponent.transform.rotation =
                    targetTransform.rotation;
            }

            cameraSizeCoroutine = null;
        }

        public void NextCharacter()
        {
            StartCoroutine(SwitchCharacterWithDelay(+1));
        }

        public void PreviousCharacter()
        {
            StartCoroutine(SwitchCharacterWithDelay(-1));
        }

        IEnumerator SwitchCharacterWithDelay(int direction)
        {
            if (isSwitching || characters == null || characters.Length == 0)
                yield break;

            isSwitching = true;

            yield return new WaitForSeconds(switchDelay);

            currentIndex += direction;

            if (currentIndex >= characters.Length)
                currentIndex = 0;

            if (currentIndex < 0)
                currentIndex = characters.Length - 1;

            ShowCharacter(currentIndex);

            isSwitching = false;
        }

    }

}
