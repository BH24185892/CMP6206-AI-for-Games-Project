using UnityEngine;

public class ChickenFSM : MonoBehaviour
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
    private float avoidStrength = 4f;
    private float rayAngle = 35f;
    private LayerMask obstacleMask;

  
    private LayerMask animalMask;
    private float fleeDetectionRadius = 1f;
    private float fleeSpeed = 2.5f;
    private float fleeDuration = 3.5f;   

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

        return avoidance * avoidStrength;
    }

    private bool IsAnimalNearby(Vector3 position)
    {
        Collider[] nearbyAnimals = Physics.OverlapSphere(position, fleeDetectionRadius, animalMask, QueryTriggerInteraction.Collide);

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
        ChickenFSM chicken;
        private Vector3 targetPosition;

        public WanderState(ChickenFSM chicken)
        {
            this.chicken = chicken;
        }

        public override void enter()
        {
            Debug.Log("Entering Wander State");
            targetPosition = PickValidTarget();
        }

        public override void input()
        {
            if (chicken.IsAnimalNearby(chicken.transform.position))
            {
                chicken.chicken.changeState(new FleeState(chicken));
            }
        }

        public override void update()
        {
            Vector3 position = chicken.transform.position;
            Vector3 direction = targetPosition - position;

            float sqrDistance = direction.sqrMagnitude;
            if (sqrDistance <= 0.25f)
            {
                targetPosition = PickValidTarget();
                return;
            }

            Vector3 desiredDirection = direction / Mathf.Sqrt(sqrDistance);
            Vector3 avoidanceDirection = chicken.GetAvoidanceDirection(position, desiredDirection);

            Vector3 finalDirection = desiredDirection + avoidanceDirection;

            if (finalDirection.sqrMagnitude < 0.0001f)
            {
                finalDirection = Vector3.Cross(desiredDirection, Vector3.up);
            }

            finalDirection.Normalize();

            chicken.transform.position += finalDirection * chicken.moveSpeed * Time.deltaTime;
        }

        private Vector3 PickValidTarget()
        {
            const int maxAttempts = 10;

            for (int i = 0; i < maxAttempts; i++)
            {
                Vector2 wanderRange = Random.insideUnitCircle * chicken.wanderRad;
                Vector3 candidate = chicken.transform.position + new Vector3(wanderRange.x, 0f, wanderRange.y);

                Vector3 toCandidate = candidate - chicken.transform.position;
                float distance = toCandidate.magnitude;

                //Preventing the chicken from picking an inaccessible target
                bool pathBlocked = Physics.Raycast(
                    chicken.transform.position + Vector3.up * 0.3f,
                    toCandidate.normalized,
                    distance,
                    chicken.obstacleMask,
                    QueryTriggerInteraction.Collide);

                bool insideObstacle = Physics.CheckSphere(candidate, 0.3f, chicken.obstacleMask, QueryTriggerInteraction.Collide);

                if (!pathBlocked && !insideObstacle)
                {
                    return candidate;
                }
            }
            return chicken.transform.position;
        }
    }

    class FleeState : State
    {
        ChickenFSM chicken;
        private float fleeTimer;
        private Vector3 lastFleeDirection;

        public FleeState(ChickenFSM chicken)
        {
            this.chicken = chicken;
        }
        public override void enter()
        {
            Debug.Log("Entering Flee State");
            fleeTimer = 0f;
            lastFleeDirection = Vector3.zero;
        }
        public override void input()
        {
            fleeTimer += Time.deltaTime;

            if (fleeTimer >= chicken.fleeDuration)
            {
                chicken.chicken.changeState(new WanderState(chicken));
            }
        }
        public override void update()
        {
            Vector3 position = chicken.transform.position;
            Vector3 fleeDirection = GetFleeDirection(position);

            if (fleeDirection.sqrMagnitude >= 0.0001f)
            {
                lastFleeDirection = fleeDirection.normalized;
            }

            Vector3 avoidanceDirection = chicken.GetAvoidanceDirection(position, lastFleeDirection);

            Vector3 finalDirection = lastFleeDirection + avoidanceDirection;

            if (finalDirection.sqrMagnitude < 0.0001f)
            {
                finalDirection = Vector3.Cross(lastFleeDirection, Vector3.up);
            }

            finalDirection.Normalize();

            chicken.transform.position += finalDirection * chicken.fleeSpeed * Time.deltaTime;
        }

        private Vector3 GetFleeDirection(Vector3 position)
        {
            Collider[] nearbyAnimals = Physics.OverlapSphere(position, chicken.fleeDetectionRadius, chicken.animalMask, QueryTriggerInteraction.Collide);

            if (nearbyAnimals.Length == 0)
            {
                return Vector3.zero;
            }

            Vector3 awayDirection = Vector3.zero;

            foreach (Collider animal in nearbyAnimals)
            {
                if (animal.transform.root == chicken.transform.root)
                {
                    continue;
                }

                Vector3 away = position - animal.transform.position;
                float sqrDistance = away.sqrMagnitude;

                if (sqrDistance < 0.0001f)
                {
                    continue;
                }

                awayDirection += away / Mathf.Sqrt(sqrDistance);
            }

            return awayDirection;
        }
    }




    class Chicken
    {
        private State currentState;

        public void start(ChickenFSM owner)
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

    private Chicken chicken;

    void Start()
    {
        obstacleMask = LayerMask.GetMask("Walls");
        animalMask = LayerMask.GetMask("Animals");

        chicken = new Chicken();
        chicken.start(this);
    }

    void Update()
    {
        chicken.input();
        chicken.update();
    }
}
