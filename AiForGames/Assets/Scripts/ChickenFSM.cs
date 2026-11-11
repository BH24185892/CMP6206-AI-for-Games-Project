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



    float wanderRad = 5f;
    float moveSpeed = 1f;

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
            Vector2 WanderRange = Random.insideUnitCircle * chicken.wanderRad;
            targetPosition = chicken.transform.position + new Vector3(WanderRange.x, 0f, WanderRange.y);
        }

        public override void input()
        {
            
        }

        public override void update()
        {
            Vector3 position = chicken.transform.position;
            Vector3 direction = targetPosition - position;

            if (direction.magnitude <= 0.5f)
            {
                Vector2 WanderRange = Random.insideUnitCircle * chicken.wanderRad;
                targetPosition = chicken.transform.position + new Vector3(WanderRange.x, 0f, WanderRange.y);
                return;
            }

            chicken.transform.position += direction.normalized * chicken.moveSpeed * Time.deltaTime;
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
        chicken = new Chicken();
        chicken.start(this);
    }

    void Update()
    {
        chicken.input();
        chicken.update();
    }
}
