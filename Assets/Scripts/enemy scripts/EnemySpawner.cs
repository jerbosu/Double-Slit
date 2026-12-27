using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.UIElements;

public class EnemySpawner : MonoBehaviour
{
    public List<GameObject> enemyPrefabs;
    public float spawnInterval = 5f;
    public float spawnRadius = 5f;

    void Start()
    {
        StartCoroutine(Spawn());
    }

    IEnumerator Spawn()
    {
        while (true)
        {
            for (int i = 0; i < enemyPrefabs.Count; i++)
            {
                Vector2 spawnPos = (Vector2)transform.position + Random.insideUnitCircle * spawnRadius;
                Instantiate(enemyPrefabs[i], spawnPos, Quaternion.identity);
            }
            yield return new WaitForSeconds(spawnInterval);
        }
    }
}