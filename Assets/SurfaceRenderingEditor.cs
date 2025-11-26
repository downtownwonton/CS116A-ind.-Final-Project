using UnityEngine;
using UnityEditor;
using System.IO;
using System;
using itk.simple;
using g3;
using gs;
using System.Runtime.InteropServices;

public class SurfaceRenderingEditor : EditorWindow
{
    //Variables for getting files
    private string datasetFolder;
    private string modelName;

    //Variables for GUI
    private bool groupEnabled;
    private double numCells;
    private float edgeLengthMultiplier;
    private int remeshPasses;
    private int reducedTriangleCount;
    [MenuItem("CS116A/Create3DModel")]

    public static void ShowWindow()
    {
        EditorWindow.GetWindow(typeof(SurfaceRenderingEditor));    
    }

     private void OnGUI()
    {
        GUILayout.Label("Settings", EditorStyles.boldLabel);

        if (GUILayout.Button("Browse a Folder"))
        {
            // Open a folder panel to select a folder
            datasetFolder = EditorUtility.OpenFolderPanel("Select DICOM Directory", "", "");
            modelName = Path.GetFileName(datasetFolder);
        }

        datasetFolder = EditorGUILayout.TextField("Selected Folder:", datasetFolder);
        modelName = EditorGUILayout.TextField("Model Name:", modelName);

        groupEnabled = EditorGUILayout.BeginToggleGroup("Optional Settings", groupEnabled);
        numCells = EditorGUILayout.DoubleField("NumCells:", numCells);
        edgeLengthMultiplier = EditorGUILayout.FloatField("EdgeLengthMultiplier:", edgeLengthMultiplier);
        remeshPasses = EditorGUILayout.IntField("Smoothing Iteration:", remeshPasses);
        reducedTriangleCount = EditorGUILayout.IntField("ReducedTriangleCount:", reducedTriangleCount);
        EditorGUILayout.EndToggleGroup();
    
        if (GUILayout.Button("Reconstruct 3D Model"))
        {
            if (datasetFolder.Length > 0)
            {
              // Your DICOM image reading and mesh reconstruction codes
            var imageFileReader = new ImageSeriesReader();
            VectorString dicom_names = ImageSeriesReader.GetGDCMSeriesFileNames(datasetFolder);
            imageFileReader.SetFileNames(dicom_names);
            var volImage = imageFileReader.Execute();  

            var volumeImage = SimpleITK.Cast(volImage, PixelIDValueEnum.sitkFloat32);
            var resampledImage = ResampleVolumeImage(volumeImage);
            //Construct the grid for Marching Cubes
            int depth = (int)resampledImage.GetDepth();
            int height = (int)resampledImage.GetHeight();
            int width = (int)resampledImage.GetWidth();
            int length = width * height * depth;
            
            IntPtr bufferImg = resampledImage.GetBufferAsFloat();

            float[] bufferAsArrayImg = new float[length]; // Allocates new memory the size of input
            Marshal.Copy(bufferImg, bufferAsArrayImg, 0, length); 

            DenseGrid3f grid = new DenseGrid3f(width, height, depth, 1);  

            for (int k = 0; k < depth; k++)
            {
                for (int j = 0; j < height; j++)
                {
                    for (int i = 0; i < width; i++)
                    {
                        int idx = i + width * (j + height * k);
                        float pixel = bufferAsArrayImg[idx];

                        if (pixel > 0) 
                        {
                            grid[idx] = -pixel; //Assign value to liver grid 
                        }
                    }
                }
            }

            //From Assignment 5, Marching Cubes algo
            double cellsize = resampledImage.GetSpacing()[0];
            var iso = new DenseGridTrilinearImplicit(grid, Vector3f.Zero, cellsize);

            MarchingCubes c = new MarchingCubes();
            c.Implicit = iso;
            c.RootMode = MarchingCubes.RootfindingModes.Bisection;      // cube-edge convergence method
            c.RootModeSteps = 5;                                        // number of iterations
            c.Bounds = iso.Bounds();
            c.CubeSize = c.Bounds.MaxDim / numCells;
            c.Bounds.Expand(3 * c.CubeSize);                            
            c.Generate();
            DMesh3 _result = c.Mesh;

            float smoothSpeedT = 1.0f;

            Remesher _remesh = new Remesher(_result);
            _remesh.PreventNormalFlips = true;
            _remesh.SetTargetEdgeLength(edgeLengthMultiplier);
            _remesh.SmoothSpeedT = smoothSpeedT;
            _remesh.SetProjectionTarget(MeshProjectionTarget.Auto(_result));

            for (int k = 0; k < remeshPasses; ++k)
                _remesh.BasicRemeshPass();

            Reducer _reducer = new Reducer(_result);
            _reducer.ReduceToTriangleCount(reducedTriangleCount); 

            MeshNormals.QuickCompute(_result);
            var centroid = new Vector3d(width, height, depth)/2;
            MeshTransforms.Translate(_result, centroid * -1);
            MeshTransforms.FlipLeftRightCoordSystems(_result);

            var savePath = $"{Application.dataPath}/{modelName}.obj";
            Debug.Log(savePath);
            g3UnityUtils.WriteOutputMesh(_result, savePath);        
            
              this.Close();
            }
        }

    }    

     private Image ResampleVolumeImage(Image _volumeImage)
    {
        // Create a ResampleImageFilter
        ResampleImageFilter resample = new ResampleImageFilter();

        // Set the interpolator (e.g., Linear)
        resample.SetInterpolator(InterpolatorEnum.sitkLinear);

        // Set the output direction and origin to match the input image
        resample.SetOutputDirection(_volumeImage.GetDirection());
        resample.SetOutputOrigin(_volumeImage.GetOrigin());

        // Define the new spacing
        VectorDouble newSpacing = new VectorDouble { 1.0, 1.0, 1.0 }; //To get it works with Marching cube's cell
        resample.SetOutputSpacing(newSpacing);

        // Calculate the new size based on the new spacing
        var originalSize = _volumeImage.GetSize();
        var originalSpacing = _volumeImage.GetSpacing();
        VectorUInt32 newSize = new VectorUInt32();

        for (int i = 0; i < _volumeImage.GetDimension(); i++)
        {
            newSize.Add((uint)Math.Ceiling(originalSize[i] * originalSpacing[i] / newSpacing[i]));
        }

        resample.SetSize(newSize);

        // Set a default pixel value for points outside the original image bounds
        resample.SetDefaultPixelValue(0.0); 

        // Execute the resampling
        var volumeImage = resample.Execute(_volumeImage);

        //SimpleITK.WriteImage(volumeImage, "E:/portalvein.mhd");

        return volumeImage;
    }
}
