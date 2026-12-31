using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class EnemySpawner : MonoBehaviour
{
    /// <summary> List of enemy prefabs to spawn </summary>
    [SerializeField] private List<GameObject> enemyPrefabs;

    [Tooltip("Each entry matches the prefab at the same index. Missing entries use Spawn Interval.")]
    [SerializeField] private List<float> enemySpawnIntervals = new List<float>();
    [Tooltip("Each entry matches the prefab at the same index. Missing entries use Spawn Radius.")]
    [SerializeField] private List<float> enemySpawnRadii = new List<float>();

    /// <summary> Default spawn interval and radius </summary>
    [SerializeField] private float spawnInterval = 5f, spawnRadius = 5f;

    void Start()
    {
        if (enemyPrefabs == null)
        {
            Debug.LogError("No enemy prefabs provided to spawn!", this);
            return;
        }

        // start a spawn coroutine for each prefab
        for (int i = 0; i < enemyPrefabs.Count; i++)
        {
            StartCoroutine(Spawn(i));
        }
    }

    IEnumerator Spawn(int index)
    {
        // error handling
        GameObject enemyPrefab = enemyPrefabs[index];
        if (enemyPrefab == null)
        {
            Debug.LogError($"Enemy prefab at index {index} is not assigned.", this);
            yield break;
        }

        // if enemySpawnIntervals[index] != null use it, otherwise use default spawn interval
        float interval = enemySpawnIntervals != null && index < enemySpawnIntervals.Count
            ? enemySpawnIntervals[index]
            : spawnInterval;
        // same with radius
        float radius = enemySpawnRadii != null && index < enemySpawnRadii.Count
            ? enemySpawnRadii[index]
            : spawnRadius;
            
        // lol
        if (interval <= 0f)
        {
            Debug.LogError($"Spawn interval for enemy at index {index} must be greater than zero.", this);
            yield break;
        }

        // continuously spawn
        while (true)
        {
            Vector2 spawnPos = (Vector2)transform.position + Random.insideUnitCircle * radius;
            Instantiate(enemyPrefab, spawnPos, Quaternion.identity);
            yield return new WaitForSeconds(interval);
        }
    }
}