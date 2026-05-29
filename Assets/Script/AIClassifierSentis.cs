using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using Unity.Collections;
using UnityEngine.XR.ARSubsystems;

public class AIClassifierSentis : MonoBehaviour
{
    public TextMeshProUGUI resultText;
    public Button detectButton;
    public ARCameraManager cameraManager;

    public GameObject plasticPrefab;
    public GameObject metalPrefab;
    public GameObject paperPrefab;
    public GameObject glassPrefab;

    private GameObject spawnedObject;

    private string serverURL = "http://192.168.1.16:5000/predict";

    const int IMAGE_SIZE = 224;

    void Start()
    {
        detectButton.onClick.RemoveAllListeners();

        detectButton.onClick.AddListener(() =>
        {
            StartCoroutine(Detect());
        });

        resultText.text = "Result: Waiting...";
    }

    IEnumerator Detect()
    {
        resultText.text = "Capturing image...";

        if (!cameraManager.TryAcquireLatestCpuImage(out XRCpuImage image))
        {
            resultText.text = "Camera not ready";
            yield break;
        }

        var conversionParams = new XRCpuImage.ConversionParams
        {
            inputRect = new RectInt(0, 0, image.width, image.height),

            outputDimensions = new Vector2Int(
                IMAGE_SIZE,
                IMAGE_SIZE
            ),

            outputFormat = TextureFormat.RGB24,

            transformation = XRCpuImage.Transformation.MirrorY
        };

        int size = image.GetConvertedDataSize(conversionParams);

        var buffer = new NativeArray<byte>(
            size,
            Allocator.Temp
        );

        image.Convert(conversionParams, buffer);

        image.Dispose();

        Texture2D texture = new Texture2D(
            IMAGE_SIZE,
            IMAGE_SIZE,
            TextureFormat.RGB24,
            false
        );

        texture.LoadRawTextureData(buffer);

        texture.Apply();

        buffer.Dispose();

        byte[] imageBytes = texture.EncodeToJPG();

        Destroy(texture);

        resultText.text = "Sending to AI server...";

        WWWForm form = new WWWForm();

        form.AddBinaryData(
            "image",
            imageBytes,
            "image.jpg",
            "image/jpeg"
        );

        using (UnityWebRequest www =
            UnityWebRequest.Post(serverURL, form))
        {
            yield return www.SendWebRequest();

            if (www.result != UnityWebRequest.Result.Success)
            {
                resultText.text =
                    "Error:\n" + www.error;

                yield break;
            }

            PredictionResponse response =
                JsonUtility.FromJson<PredictionResponse>(
                    www.downloadHandler.text
                );

            resultText.text =
                "Result: " + response.label +
                "\nConfidence: " +
                response.confidence.ToString("F1") + "%";

            SpawnARObject(response.label);
        }
    }

    void SpawnARObject(string label)
    {
        if (spawnedObject != null)
        {
            Destroy(spawnedObject);
        }

        GameObject prefab = null;

        string guideText = "";

        string lower = label.ToLower();

        if (lower.Contains("plastic"))
        {
            prefab = plasticPrefab;

            guideText =
                "Plastic ♻️\n" +
                "Put plastic in the plastic recycling bin.\n" +
                "Clean it before recycling.";
        }

        else if (lower.Contains("metal"))
        {
            prefab = metalPrefab;

            guideText =
                "Metal ♻️\n" +
                "Put metal in the metal recycling bin.\n" +
                "Metal cans are recyclable.";
        }

        else if (lower.Contains("paper"))
        {
            prefab = paperPrefab;

            guideText =
                "Paper ♻️\n" +
                "Put paper in the paper recycling bin.\n" +
                "Keep it dry and clean.";
        }

        else if (lower.Contains("glass"))
        {
            prefab = glassPrefab;

            guideText =
                "Glass ♻️\n" +
                "Put glass in the glass recycling bin.\n" +
                "Do not mix it with plastic.";
        }

        else
        {
            resultText.text += "\nNo AR object found.";
            return;
        }

        Vector3 spawnPosition =
            Camera.main.transform.position +
            Camera.main.transform.forward * 1.2f;

        Quaternion spawnRotation =
            Quaternion.LookRotation(
                Camera.main.transform.forward
            );

        spawnedObject = Instantiate(
            prefab,
            spawnPosition,
            spawnRotation
        );

        TextMeshProUGUI uiText =
            spawnedObject.GetComponentInChildren<TextMeshProUGUI>();

        if (uiText != null)
        {
            uiText.text = guideText;
        }
    }

    [System.Serializable]
    public class PredictionResponse
    {
        public string label;

        public float confidence;
    }
}