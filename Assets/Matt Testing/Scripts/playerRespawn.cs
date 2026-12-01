using UnityEngine;
using System.Collections;
using UnityEngine.UI;
using TMPro;
using Unity.Netcode;

public class playerRespawn : NetworkBehaviour
{
    /// <summary>
    /// 
    /// Handles the respawning for a player
    /// 
    /// When the health reaches 0, all input is ignored, then after a delay the player is moved to a random spawn location, input is resumed
    /// 
    /// </summary>
    /// 

    public delegate void OnPlayerRespawnCallback(NetworkObject respawnedPlayer);

    private tankMovement movement;
    private tankCameraMovement TankCam;
    private playerAbilityManager upgrade;
    private playerShooting shooting;
    private playerHealth health;

    private NetworkObject networkObject;

    private GameObject[] respawnPoints;

    [SerializeField] private TMP_Text countdownText;

    [SerializeField] private GameObject deathUI;

    [SerializeField] private float respawnTime;

    public bool isDead; // public flag used for lose condition

    private int countdownTime;

    //private Coroutine countdownCoroutine;

    [SerializeField] private Rigidbody rb;

    [SerializeField] private bool canDie;

    public static OnPlayerRespawnCallback OnPlayerRespawn { get; set; }

    private void Awake()
    {
        //sets player action refrecenes
        movement = gameObject.GetComponent<tankMovement>();
        TankCam = gameObject.GetComponent<tankCameraMovement>();
        upgrade = gameObject.GetComponent<playerAbilityManager>();
        shooting = gameObject.GetComponent<playerShooting>();
        health = gameObject.GetComponent<playerHealth>();
        networkObject = gameObject.GetComponent<NetworkObject>();

        respawnPoints = GameObject.FindGameObjectsWithTag("Respawn");

    }
    void Start()
    {
        countdownTime = Mathf.RoundToInt(respawnTime);
    }

    public override void OnNetworkSpawn() {
        StartCoroutine(startDeathDelay());
    }


    void Update()
    {
        if(health.currentHealth.Value <= 0 && canDie)
        {
            respawn();
        }
    }


    public void respawn()
    {
        StopAllCoroutines();
        StartCoroutine(startRespawn());
    }

    private IEnumerator startRespawn()
    {
        Debug.Log("Start respawn");
        isDead = true;
        canDie = false;
        setPlayerActions(false); // Stops the player actions

        StartCoroutine(CountdownRoutine(countdownTime)); // activates the UI

        rb.linearVelocity = new Vector3(0, 0, 0); // stops the player velocity

        yield return new WaitForSeconds(respawnTime); // wait for respawn delay

        endRespawn();
    }





    private void endRespawn()
    {

        setPlayerActions(true); //resuems player actions
        Vector3 spawnPos = respawnPoints[Random.Range(0, respawnPoints.Length)].transform.position;



        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        rb.position = spawnPos; // physics-safe reposition
        transform.rotation = Quaternion.Euler(0, 0, 0);

        deathUI.SetActive(false); // de-activates the UI

        if (networkObject != null)
        {
            OnPlayerRespawn?.Invoke(networkObject);
        }
        canDie = true;
        isDead = false;
    }



    private void setPlayerActions(bool setBool) //stops / restarts the player from being able to shoot, use upgrades, shoot, takening damage and movign 
    {
        movement.canMove = setBool;
        upgrade.canUseAbilites = setBool;
        shooting.canShoot = setBool;
        health.canTakeDamage = setBool;
        TankCam.canMove = setBool;

        health.currentHealth.Value = health.baseMaxHealth;
    }


    /*
    private void startCountdown(int seconds)
    {
        deathUI.SetActive(true);

        if (countdownCoroutine != null) 
        { 
            StopCoroutine(countdownCoroutine);
        }

        countdownCoroutine = StartCoroutine(CountdownRoutine(seconds));
    }
    */

    private IEnumerator CountdownRoutine(int seconds) // Handles the Respawn countdown UI
    {
        print("Countdonw routiune working");
        deathUI.SetActive(true);
        int timeLeft = seconds;
        while (timeLeft > 0)
        {
            countdownText.text = timeLeft.ToString();
            yield return new WaitForSeconds(1f);
            timeLeft--;
        }
        countdownText.text = "0";
    }



    IEnumerator startDeathDelay()
    {
        yield return new WaitForSeconds(2f);
        canDie = true;


    }



}
