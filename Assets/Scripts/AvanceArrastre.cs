using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class AvanceArrastre : MonoBehaviour
{
    public float velocidad = 0.35f;
    public float distanciaRecorrido = 0f;

    private CharacterController cuerpo;
    private Vector3 inicioRecorrido;

    void Awake()
    {
        cuerpo = GetComponent<CharacterController>();
        cuerpo.minMoveDistance = 0f;

        inicioRecorrido = transform.position;
    }

    void Update()
    {
        cuerpo.SimpleMove(transform.forward * velocidad);

        if (distanciaRecorrido > 0f)
        {
            if (Vector3.Distance(inicioRecorrido, transform.position)
                >= distanciaRecorrido)
            {
                transform.Rotate(0f, 180f, 0f);
                inicioRecorrido = transform.position;
            }
        }
    }
}
