using UnityEngine;
using System.Diagnostics;
public class BoidManagerGPU : MonoBehaviour
{
    [Header("Configurações da Simulação")]
    public int numBoids = 10000; // Começamos com um número maior na GPU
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
    public ComputeShader boidComputeShader;

    private BoidData[] boidsData;
    private Transform[] boidTransforms;
    private ComputeBuffer boidBuffer;
    private int kernelIndex;

    public struct BoidData
    {
        public Vector3 position;
        public float pad1;
        public Vector3 velocity;
        public float pad2;
    }


    void Start()
    {
        InitializeBoids();
    }

    void Update()
    {
        if (benchmarkConcluido && pausarAposBenchmark) return;

        if (!benchmarkConcluido)
        {
            System.Diagnostics.Stopwatch timer = System.Diagnostics.Stopwatch.StartNew();
            SimulateBoidsGPU();
            timer.Stop();

            totalTime += (float)timer.Elapsed.TotalMilliseconds;
            frameCount++;

            if (frameCount >= maxSamples)
            {
                float averageTime = totalTime / maxSamples;
                UnityEngine.Debug.Log($"MÉDIA GPU: {averageTime} ms");
                benchmarkConcluido = true;
            }
        }
        else
        {
            SimulateBoidsGPU();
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

        // Tamanho do buffer: 2 Vector3 = 6 floats = 24 bytes
        boidBuffer = new ComputeBuffer(numBoids, 32);
        boidBuffer.SetData(boidsData);

        kernelIndex = boidComputeShader.FindKernel("CSMain");
    }

    void SimulateBoidsGPU()
    {
        // Envia variáveis para a GPU
        boidComputeShader.SetInt("numBoids", numBoids);
        boidComputeShader.SetFloat("perceptionRadius", perceptionRadius);
        boidComputeShader.SetFloat("separationWeight", separationWeight);
        boidComputeShader.SetFloat("alignmentWeight", alignmentWeight);
        boidComputeShader.SetFloat("cohesionWeight", cohesionWeight);
        boidComputeShader.SetFloat("maxSpeed", maxSpeed);
        boidComputeShader.SetFloat("areaSize", areaSize);
        boidComputeShader.SetFloat("deltaTime", Time.deltaTime);

        // Vincula o buffer e roda os cálculos
        boidComputeShader.SetBuffer(kernelIndex, "boidsBuffer", boidBuffer);

        // Define grupos de threads (múltiplos de 256, conforme o shader)
        int threadGroups = Mathf.CeilToInt(numBoids / 256f);
        boidComputeShader.Dispatch(kernelIndex, threadGroups, 1, 1);

        // Recupera os dados processados da GPU para a CPU
        boidBuffer.GetData(boidsData);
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

    // Libera a memória de vídeo ao encerrar
    void OnDestroy()
    {
        if (boidBuffer != null)
        {
            boidBuffer.Release();
        }
    }
}