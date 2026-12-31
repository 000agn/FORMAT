using System.Linq;
using UnityEngine;

internal sealed class StreetDroneDisplay : MonoBehaviour
{
    private Vector3 anchor;
    private float phase;
    private Transform[] rotors;

    internal static void Place(Transform street, System.Action<Object> own)
    {
        var models = new DroneShowcaseModels(own).Build();
        for (int i = 0; i < models.Count; i++)
        {
            var drone = models[i];
            drone.transform.SetParent(street, false);
            drone.name += " hover display";
            drone.transform.SetLocalPositionAndRotation(
                new Vector3((i - 2) * 2.35f, 2.7f + (i % 2) * .65f, 75f + (i % 2) * 1.2f),
                Quaternion.Euler(0, 180f + (i - 2) * 8f, 0));
            drone.transform.localScale *= 1.65f;
            var display = drone.AddComponent<StreetDroneDisplay>();
            display.anchor = drone.transform.localPosition;
            display.phase = i * 1.7f;
            display.rotors = drone.GetComponentsInChildren<Transform>().Where(part => part.name == "Rotor").ToArray();
        }
    }

    private void Update()
    {
        transform.localPosition = anchor + Vector3.up * (.16f * Mathf.Sin(Time.time * 1.9f + phase));
        for (int i = 0; i < rotors.Length; i++)
            rotors[i].Rotate(0, (i % 2 == 0 ? 1f : -1f) * 1100f * Time.deltaTime, 0);
    }
}
