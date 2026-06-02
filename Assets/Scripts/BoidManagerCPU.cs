using UnityEngine;
using System.Diagnostics;
public class BoidManagerCPU : MonoBehaviour
{
    [Header("Configurações da Simulação")]
    public int numBoids = 1000;
    public float areaSize = 20f;
    public float maxSpeed = 5f;

    [Header("Pesos das Regras (Boids)")]
    public float perceptionRadius = 2.5f;
    public float separationWeight = 1.5f;
    public float alignmentWeight = 1.0f;
    public float cohesionWeight = 1.0f;

    [Header("Controle de Benchmark")]
    public int maxSamples = 200;
    public bool pausarAposBenchmark = false;

    private float totalTime = 0f;
    private int frameCount = 0;
    private bool benchmarkConcluido = false;

    [Header("Referências")]
    public GameObject boidPrefab;

    private BoidData[] boidsData;
    private Transform[] boidTransforms;

    public struct BoidData
    {
        public Vector3 position;
        public Vector3 velocity;
    }

    void Start()
    {
        InitializeBoids();
    }

    void Update()
    {
        // Se terminou e deve pausar, congela tudo
        if (benchmarkConcluido && pausarAposBenchmark) return;

        if (!benchmarkConcluido)
        {
            System.Diagnostics.Stopwatch timer = System.Diagnostics.Stopwatch.StartNew();
            SimulateBoidsCPU();
            timer.Stop();

            totalTime += (float)timer.Elapsed.TotalMilliseconds;
            frameCount++;

            // Calcula a média e finaliza a medição
            if (frameCount >= maxSamples)
            {
                float averageTime = totalTime / maxSamples;
                UnityEngine.Debug.Log($"{averageTime} ms");
                benchmarkConcluido = true;
            }
        }
        else
        {
            // Continua calculando sem o peso do cronômetro
            SimulateBoidsCPU();
        }

        UpdateTransforms();
    }

    void InitializeBoids()
    {
        boidsData = new BoidData[numBoids];
        boidTransforms = new Transform[numBoids];

        for (int i = 0; i < numBoids; i++)
        {
            Vector3 startPos = Random.insideUnitSphere * areaSize;

            boidsData[i].position = startPos;
            boidsData[i].velocity = Random.insideUnitSphere * maxSpeed;

            GameObject obj = Instantiate(boidPrefab, startPos, Quaternion.identity);
            boidTransforms[i] = obj.transform;
        }
    }

    void SimulateBoidsCPU()
    {
        // Cálculo Serial O(N²) - O gargalo de performance
        for (int i = 0; i < numBoids; i++)
        {
            Vector3 separation = Vector3.zero;
            Vector3 alignment = Vector3.zero;
            Vector3 cohesion = Vector3.zero;
            int neighborCount = 0;

            for (int j = 0; j < numBoids; j++)
            {
                if (i == j) continue; // Ignora a si mesmo

                Vector3 offset = boidsData[j].position - boidsData[i].position;
                float sqrDst = offset.sqrMagnitude;

                // Verifica se o vizinho está dentro do raio de visão
                if (sqrDst < perceptionRadius * perceptionRadius)
                {
                    separation -= offset / sqrDst; // Força repulsiva cresce com a proximidade
                    alignment += boidsData[j].velocity;
                    cohesion += boidsData[j].position;
                    neighborCount++;
                }
            }

            if (neighborCount > 0)
            {
                alignment /= neighborCount;
                cohesion = (cohesion / neighborCount) - boidsData[i].position;
            }

            // Soma das forças
            Vector3 force = (separation * separationWeight) +
                            (alignment * alignmentWeight) +
                            (cohesion * cohesionWeight);

            // Atualiza velocidade
            boidsData[i].velocity += force * Time.deltaTime;
            boidsData[i].velocity = Vector3.ClampMagnitude(boidsData[i].velocity, maxSpeed);

            // Limites da área (faz os boids voltarem para o centro)
            if (boidsData[i].position.magnitude > areaSize)
            {
                boidsData[i].velocity += -boidsData[i].position.normalized * maxSpeed * Time.deltaTime;
            }

            // Atualiza posição matemática
            boidsData[i].position += boidsData[i].velocity * Time.deltaTime;
        }
    }

    void UpdateTransforms()
    {
        // Move os objetos na tela
        for (int i = 0; i < numBoids; i++)
        {
            boidTransforms[i].position = boidsData[i].position;
            if (boidsData[i].velocity != Vector3.zero)
            {
                boidTransforms[i].rotation = Quaternion.LookRotation(boidsData[i].velocity);
            }
        }
    }
}