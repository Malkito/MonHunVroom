using UnityEngine;
using Unity.Netcode;
using TMPro;

public class populationCounter : NetworkBehaviour
{
    [SerializeField] private int maxPopulation;

    [SerializeField] TMP_Text populationText;
    private NetworkVariable<int> currentPopulation = new NetworkVariable<int>();

    [SerializeField] private int popDecreaseMin;

    [SerializeField] private int popDecreaseMax;

    public override void OnNetworkSpawn()
    {
        currentPopulation.Value = maxPopulation;
    }

    public void decreasePopulation()
    {
        currentPopulation.Value -= Random.Range(popDecreaseMin, popDecreaseMax);
        populationText.text = currentPopulation.Value.ToString();

        if(currentPopulation.Value <= 0)
        {
            currentPopulation.Value = 0;
            gameOverClientRpc();
        }
    }

    [ClientRpc]
    private void gameOverClientRpc()
    {
        GameStateManager.Instance.setNewState(GameStateManager.State.GameOver);
    }

}
