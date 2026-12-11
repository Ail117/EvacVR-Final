using UnityEngine;
using EvacVR;

[RequireComponent(typeof(BoxCollider), typeof(Rigidbody))]
public class ContactoZombi : MonoBehaviour
{
    private ControladorEvacuacionEscena2 partida;

    private void Awake()
    {
        GetComponent<BoxCollider>().isTrigger = true;

        Rigidbody cuerpo = GetComponent<Rigidbody>();
        cuerpo.isKinematic = true;
        cuerpo.useGravity = false;

        partida = FindFirstObjectByType<ControladorEvacuacionEscena2>();
    }

    private void OnTriggerEnter(Collider otro)
    {
        if (otro.CompareTag("Player") && partida != null)
            partida.JugadorAtrapado();
    }
}