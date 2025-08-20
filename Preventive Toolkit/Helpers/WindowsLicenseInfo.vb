Imports System.Management
Imports System.IO

'====================================================================
' Class: WindowsLicenseInfo
' Purpose: Retrieves Windows OS license information and optionally
'          saves it to a text file.
'====================================================================
Public Class WindowsLicenseInfo

    ' Properties to hold system/license information
    Public Property OSName As String
    Public Property OSVersion As String
    Public Property OSArchitecture As String
    Public Property Manufacturer As String
    Public Property Model As String
    Public Property ProductKey As String

    ' Constructor - calls methods to fill in properties
    Public Sub New()
        Try
            GetOSInfo()
            GetComputerInfo()
            GetProductKey()
        Catch ex As Exception
            Throw New Exception("Error initializing WindowsLicenseInfo: " & ex.Message)
        End Try
    End Sub

    '----------------------------------------------------------
    ' Get OS information using WMI (Win32_OperatingSystem)
    '----------------------------------------------------------
    Private Sub GetOSInfo()
        Using searcher As New ManagementObjectSearcher("SELECT Caption, Version, OSArchitecture FROM Win32_OperatingSystem")
            For Each obj As ManagementObject In searcher.Get()
                OSName = obj("Caption")?.ToString()
                OSVersion = obj("Version")?.ToString()
                OSArchitecture = obj("OSArchitecture")?.ToString()
            Next
        End Using
    End Sub

    '----------------------------------------------------------
    ' Get computer manufacturer/model using WMI (Win32_ComputerSystem)
    '----------------------------------------------------------
    Private Sub GetComputerInfo()
        Using searcher As New ManagementObjectSearcher("SELECT Manufacturer, Model FROM Win32_ComputerSystem")
            For Each obj As ManagementObject In searcher.Get()
                Manufacturer = obj("Manufacturer")?.ToString()
                Model = obj("Model")?.ToString()
            Next
        End Using
    End Sub

    '----------------------------------------------------------
    ' Get Windows product key (OA3xOriginalProductKey)
    '----------------------------------------------------------
    Private Sub GetProductKey()
        Try
            Using searcher As New ManagementObjectSearcher("SELECT OA3xOriginalProductKey FROM SoftwareLicensingService")
                For Each obj As ManagementObject In searcher.Get()
                    ProductKey = obj("OA3xOriginalProductKey")?.ToString()
                Next
            End Using

            ' If still empty, try alternative method
            If String.IsNullOrEmpty(ProductKey) Then
                Using searcher As New ManagementObjectSearcher("SELECT * FROM SoftwareLicensingService")
                    For Each obj As ManagementObject In searcher.Get()
                        ProductKey = obj("OA3xOriginalProductKey")?.ToString()
                    Next
                End Using
            End If

            If String.IsNullOrEmpty(ProductKey) Then
                ProductKey = "Unable to retrieve (try running as Administrator)"
            End If
        Catch ex As Exception
            ProductKey = "Error retrieving product key: " & ex.Message
        End Try
    End Sub

    '----------------------------------------------------------
    ' Return formatted string (like PowerShell output)
    '----------------------------------------------------------
    Public Overrides Function ToString() As String
        Return $"Windows OS License Information" & Environment.NewLine &
               "=============================" & Environment.NewLine & Environment.NewLine &
               $"Operating System:" & Environment.NewLine &
               $"  Name: {OSName}" & Environment.NewLine &
               $"  Version: {OSVersion}" & Environment.NewLine &
               $"  Architecture: {OSArchitecture}" & Environment.NewLine & Environment.NewLine &
               $"Computer Information:" & Environment.NewLine &
               $"  Manufacturer: {Manufacturer}" & Environment.NewLine &
               $"  Model: {Model}" & Environment.NewLine & Environment.NewLine &
               $"Product Key: {ProductKey}" & Environment.NewLine
    End Function

    '----------------------------------------------------------
    ' Save information to a text file (in app launch dir\licenses)
    '----------------------------------------------------------
    Public Sub SaveToFile(Optional ByVal outputPath As String = Nothing)
        Try
            ' Define base directory where the app is running
            Dim baseDir As String = AppDomain.CurrentDomain.BaseDirectory
            Dim licenseDir As String = Path.Combine(baseDir, "licenses")

            ' Ensure licenses folder exists
            If Not Directory.Exists(licenseDir) Then
                Directory.CreateDirectory(licenseDir)
            End If

            ' If no custom path passed, use default inside licenses folder
            If String.IsNullOrEmpty(outputPath) Then
                outputPath = Path.Combine(licenseDir, "Windows_License_Info.txt")
            End If

            ' Write file
            File.WriteAllText(outputPath, Me.ToString())

            ' Ask if user wants to open folder
            Dim result = MessageBox.Show("License information saved to:" & Environment.NewLine &
                                         outputPath & Environment.NewLine & Environment.NewLine &
                                         "Do you want to open the file location?",
                                         "Save Complete",
                                         MessageBoxButtons.YesNo,
                                         MessageBoxIcon.Question)

            If result = DialogResult.Yes Then
                ' Open folder in Explorer
                Dim folderPath As String = Path.GetDirectoryName(outputPath)
                Process.Start("explorer.exe", folderPath)
            End If

        Catch ex As Exception
            Throw New Exception("Error saving file: " & ex.Message)
        End Try
    End Sub



End Class
