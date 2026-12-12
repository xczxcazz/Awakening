using UnityEngine;

namespace Awakening.Gameplay.Marketplace
{
    /// <summary>Placeholder crowd behaviour ported from the browser prototype: wander between random points in the square.</summary>
    public sealed class Commuter : MonoBehaviour
    {
        [SerializeField] float minRadius = 6f, maxRadius = 22f;
        float _speed, _wait;
        Vector3 _target;

        void Start()
        {
            _speed = Random.Range(1.1f, 2.0f);
            _wait = Random.Range(0f, 2f);
            PickTarget();
        }

        void PickTarget()
        {
            float a = Random.value * Mathf.PI * 2f, r = Random.Range(minRadius, maxRadius);
            _target = new Vector3(Mathf.Cos(a) * r, transform.position.y, Mathf.Sin(a) * r);
        }

        void Update()
        {
            // Scaled time: commuters slow to 0.15x while the player is clicked out.
            if (_wait > 0f) { _wait -= Time.deltaTime; return; }
            Vector3 to = _target - transform.position;
            to.y = 0f;
            if (to.magnitude < 0.4f)
            {
                _wait = Random.Range(0.5f, 3f);
                PickTarget();
                return;
            }
            Vector3 step = to.normalized * _speed * Time.deltaTime;
            transform.position += step;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), 1f - Mathf.Exp(-6f * Time.deltaTime));
        }
    }
}
