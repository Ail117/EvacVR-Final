using UnityEngine;

[RequireComponent(typeof(Animator))]
public class PatrullaZombi : MonoBehaviour
{
    private Animator animador;
    private CharacterController cuerpo;

    private void Awake()
    {
        animador = GetComponent<Animator>();
        if (transform.parent != null)
            cuerpo = transform.parent.GetComponent<CharacterController>();

        if (cuerpo == null)
        {
            Debug.LogError("PatrullaZombi necesita un Character Controller en el objeto padre.", this);
            enabled = false;
            return;
        }

        animador.applyRootMotion = true;
        animador.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        cuerpo.minMoveDistance = 0f;
    }

    private void OnAnimatorMove()
    {
        if (cuerpo == null || !cuerpo.enabled) return;

        Vector3 paso = Vector3.ProjectOnPlane(animador.deltaPosition, Vector3.up);
        if (paso.sqrMagnitude < 0.0000000001f) return;

        Vector3 inicio = cuerpo.transform.position;
        CollisionFlags contacto = cuerpo.Move(paso);
        if ((contacto & CollisionFlags.Sides) == 0) return;

        // Un roce lateral permite avanzar. Solo giramos si la pared bloquea el paso.
        Vector3 avance = cuerpo.transform.position - inicio;
        if (Vector3.Dot(avance, paso) < paso.sqrMagnitude * 0.45f)
            cuerpo.transform.Rotate(Vector3.up, 90f, Space.World);
    }
}
