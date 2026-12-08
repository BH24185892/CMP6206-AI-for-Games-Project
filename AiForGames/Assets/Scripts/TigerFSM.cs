using UnityEngine;

public class TigerFSM : MonoBehaviour
{
    class State
    {
        public virtual void enter()
        {

        }
        public virtual void exit()
        {

        }
        public virtual void input()
        {

        }
        public virtual void update()
        {

        }
    }

    float wanderRad = 3f;
    float moveSpeed = 1f;
    private float avoidDistance = 3f;
    private float rayAngle = 35f;
    private LayerMask obstacleMask;

    private Vector3 GetAvoidanceDirection(Vector3 position, Vector3 moveDirection)
    {
        Vector3 rayOrigin = position + Vector3.up * 0.3f;

        Vector3 leftDirection = Quaternion.Euler(0f, -rayAngle, 0f) * moveDirection;
        Vector3 rightDirection = Quaternion.Euler(0f, rayAngle, 0f) * moveDirection;

        bool centerHit = Physics.Raycast(rayOrigin, moveDirection, out RaycastHit centerHitInfo, avoidDistance, obstacleMask, QueryTriggerInteraction.Collide);
        bool leftHit = Physics.Raycast(rayOrigin, leftDirection, out RaycastHit leftHitInfo, avoidDistance, obstacleMask, QueryTriggerInteraction.Collide);
        bool rightHit = Physics.Raycast(rayOrigin, rightDirection, out RaycastHit rightHitInfo, avoidDistance, obstacleMask, QueryTriggerInteraction.Collide);

        //Ray cast draw
        Debug.DrawRay(rayOrigin, moveDirection * avoidDistance, centerHit ? Color.red : Color.green);
        Debug.DrawRay(rayOrigin, leftDirection * avoidDistance, leftHit ? Color.red : Color.green);
        Debug.DrawRay(rayOrigin, rightDirection * avoidDistance, rightHit ? Color.red : Color.green);

        if (!centerHit && !leftHit && !rightHit)
        {
            return Vector3.zero;
        }


        Vector3 rightSide = Vector3.Cross(Vector3.up, moveDirection).normalized;
        Vector3 leftSide = -rightSide;

        Vector3 avoidance = Vector3.zero;

        if (centerHit)
        {
            float closeness = Mathf.Pow(1f - (centerHitInfo.distance / avoidDistance), 2f);
            Vector3 sideBias = (!leftHit && rightHit) ? leftSide :
                                (!rightHit && leftHit) ? rightSide :
                                (leftHit ? Mathf.Max(leftHitInfo.distance, rightHitInfo.distance) == leftHitInfo.distance ? leftSide : rightSide : rightSide);
            avoidance += sideBias * closeness;
        }

        if (leftHit)
        {
            float closeness = Mathf.Pow(1f - (leftHitInfo.distance / avoidDistance), 2f);
            avoidance += rightSide * closeness;
        }

        if (rightHit)
        {
            float closeness = Mathf.Pow(1f - (rightHitInfo.distance / avoidDistance), 2f);
            avoidance += leftSide * closeness;
        }

        return avoidance * 4f;
    }


    private LayerMask animalMask;
    private float AniDetectionRadius = 3f;
    private bool IsAnimalNearby(Vector3 position)
    {
        Collider[] nearbyAnimals = Physics.OverlapSphere(position, AniDetectionRadius, animalMask, QueryTriggerInteraction.Collide);

        foreach (Collider animal in nearbyAnimals)
        {
            if (animal.transform.root != transform.root)
            {
                return true;
            }
        }

        return false;
    }

    class WanderState : State
    {
        TigerFSM tiger;
        private Vector3 targetPosition;

        public WanderState(TigerFSM tiger)
        {
            this.tiger = tiger;
        }

        public override void enter()
        {
            Debug.Log("Tiger in Wander State");
            targetPosition = PickValidTarget();
        }

        public override void input()
        {
            if (tiger.IsAnimalNearby(tiger.transform.position))
            {
                tiger.tiger.changeState(new ChaseState(tiger));
            }
        }

        public override void update()
        {
            Vector3 position = tiger.transform.position;
            Vector3 direction = targetPosition - position;

            float sqrDistance = direction.sqrMagnitude;
            if (sqrDistance <= 0.25f)
            {
                targetPosition = PickValidTarget();
                return;
            }

            Vector3 desiredDirection = direction / Mathf.Sqrt(sqrDistance);
            Vector3 avoidanceDirection = tiger.GetAvoidanceDirection(position, desiredDirection);

            Vector3 finalDirection = desiredDirection + avoidanceDirection;

            if (finalDirection.sqrMagnitude < 0.0001f)
            {
                finalDirection = Vector3.Cross(desiredDirection, Vector3.up);
            }

            finalDirection.Normalize();

            tiger.transform.position += finalDirection * tiger.moveSpeed * Time.deltaTime;
        }

        private Vector3 PickValidTarget()
        {
            const int maxAttempts = 10;

            for (int i = 0; i < maxAttempts; i++)
            {
                Vector2 wanderRange = Random.insideUnitCircle * tiger.wanderRad;
                Vector3 candidate = tiger.transform.position + new Vector3(wanderRange.x, 0f, wanderRange.y);

                Vector3 toCandidate = candidate - tiger.transform.position;
                float distance = toCandidate.magnitude;

                //Preventing the tiger from picking an inaccessible target
                bool pathBlocked = Physics.Raycast(
                    tiger.transform.position + Vector3.up * 0.3f,
                    toCandidate.normalized,
                    distance,
                    tiger.obstacleMask,
                    QueryTriggerInteraction.Collide);

                bool insideObstacle = Physics.CheckSphere(candidate, 0.3f, tiger.obstacleMask, QueryTriggerInteraction.Collide);

                if (!pathBlocked && !insideObstacle)
                {
                    return candidate;
                }
            }
            return tiger.transform.position;
        }
    }


    private float chaseSpeed = 2.5f;
    private float chaseDuration = 3.5f;

    class ChaseState : State
    {
        TigerFSM tiger;
        private float chaseTimer;
        private Vector3 lastChaseDirection;

        public ChaseState(TigerFSM tiger)
        {
            this.tiger = tiger;
        }
        public override void enter()
        {
            Debug.Log("Tiger in Chase State");
            chaseTimer = 0f;
            lastChaseDirection = Vector3.zero;
        }
        public override void input()
        {
            chaseTimer += Time.deltaTime;

            if (chaseTimer >= tiger.chaseDuration)
            {
                tiger.tiger.changeState(new WanderState(tiger));
            }
        }
        public override void update()
        {
            Vector3 position = tiger.transform.position;
            Vector3 ChaseDirection = GetChaseDirection(position);

            if (ChaseDirection.sqrMagnitude >= 0.0001f)
            {
                lastChaseDirection = ChaseDirection.normalized;
            }

            Vector3 avoidanceDirection = tiger.GetAvoidanceDirection(position, lastChaseDirection);

            Vector3 finalDirection = lastChaseDirection + avoidanceDirection;

            if (finalDirection.sqrMagnitude < 0.0001f)
            {
                finalDirection = Vector3.Cross(lastChaseDirection, Vector3.up);
            }

            finalDirection.Normalize();

            tiger.transform.position += finalDirection * tiger.chaseSpeed * Time.deltaTime;
        }

        private Vector3 GetChaseDirection(Vector3 position)
        {
            Collider[] nearbyAnimals = Physics.OverlapSphere(position, tiger.AniDetectionRadius, tiger.animalMask, QueryTriggerInteraction.Collide);

            if (nearbyAnimals.Length == 0)
            {
                return Vector3.zero;
            }

            Vector3 towardsDirection = Vector3.zero;

            foreach (Collider animal in nearbyAnimals)
            {
                if (animal.transform.root == tiger.transform.root)
                {
                    continue;
                }

                Vector3 towards = animal.transform.position - position;
                float sqrDistance = towards.sqrMagnitude;

                if (sqrDistance < 0.0001f)
                {
                    continue;
                }

                towardsDirection += towards / Mathf.Sqrt(sqrDistance);
            }

            return towardsDirection;
        }
    }


    class Tiger
    {
        private State currentState;

        public void start(TigerFSM owner)
        {
            currentState = new WanderState(owner);
            currentState.enter();
        }

        public void changeState(State newState)
        {
            currentState.exit();
            currentState = newState;
            currentState.enter();
        }
        public void input()
        {
            currentState.input();
        }
        public void update()
        {
            currentState.update();
        }
    }

    private Tiger tiger;

    void Start()
    {
        obstacleMask = LayerMask.GetMask("Walls");
        animalMask = LayerMask.GetMask("Animals", "Chickens");

        tiger = new Tiger();
        tiger.start(this);
    }

    void Update()
    {
        tiger.input();
        tiger.update();
    }
}
