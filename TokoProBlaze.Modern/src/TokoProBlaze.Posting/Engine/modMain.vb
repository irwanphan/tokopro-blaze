' Disalin dari Program Kecil/_key/Module/clsKSP (2026-02-24). Rumus tidak diubah.
Imports System.Globalization
'Imports System.Text
Imports System.IO
Imports System.Security
Imports System.Security.Cryptography
Imports System.Runtime.InteropServices
Imports System.Text.RegularExpressions
Imports System.Text


Module modMain
    Public DB_IPSERVER As String = vbNullString
    Public DB_PORT As String = vbNullString
    Public DB_USERNAME As String = vbNullString
    Public DB_PASSWORD As String = vbNullString
    Public DB_DATABASE As String = vbNullString


    Public Function MD5(ByVal strData As String) As String
        Dim objMD5 As New System.Security.Cryptography.MD5CryptoServiceProvider
        Dim arrData() As Byte
        Dim arrHash() As Byte

        arrData = System.Text.Encoding.UTF8.GetBytes(strData)
        arrHash = objMD5.ComputeHash(arrData)
        objMD5 = Nothing
        Return ByteArrayToString(arrHash)
    End Function
    Private Function ByteArrayToString(ByVal arrInput() As Byte) As String
        Dim strOutput As New System.Text.StringBuilder(arrInput.Length)

        For i As Integer = 0 To arrInput.Length - 1
            strOutput.Append(arrInput(i).ToString("X2"))
        Next
        Return strOutput.ToString().ToLower
    End Function


    Public Function Valid(ByVal pStr As Object) As String
        pStr = pStr & vbNullString
        pStr = Trim(Replace(pStr, "'", "''"))
        pStr = Trim(Replace(pStr, "\", "\\"))
        Valid = pStr
    End Function
    Public Function ValidFOREIGN(ByVal pStr As String) As String
        If pStr = vbNullString Then
            ValidFOREIGN = "NULL"
        Else
            pStr = Replace(pStr, "'", "''")
            pStr = Replace(pStr, "\", "\\")
            ValidFOREIGN = "'" & pStr & "'"
        End If
    End Function


    Public Function cDateDB(ByVal pTgl As Date) As String
        cDateDB = Format(pTgl, "yyyy-MM-dd")
    End Function
    Public Function cDateINDO(ByVal pTgl As Date, Optional ByVal pKar As String = "/") As String
        cDateINDO = Format(pTgl, "dd" & pKar & "MM" & pKar & "yyyy")
    End Function


    Public Function Encrypt(ByVal plainText As String) As String
        If plainText = vbNullString Then
            Return vbNullString
            Exit Function
        End If
        Try
            Dim passPhrase As String = "TD6ed83Xa9Q2kx3PWzkLm"
            Dim saltValue As String = "jdKwM42Xq10u"
            Dim hashAlgorithm As String = "SHA1"
            Dim passwordIterations As Integer = 2
            Dim initVector As String = "@1B2c3D4e5F6g7H8"

            Dim keySize As Integer = 256
            Dim initVectorBytes As Byte() = Encoding.ASCII.GetBytes(initVector)
            Dim saltValueBytes As Byte() = Encoding.ASCII.GetBytes(saltValue)
            Dim plainTextBytes As Byte() = Encoding.UTF8.GetBytes(plainText)
            Dim password As New PasswordDeriveBytes(passPhrase, saltValueBytes, hashAlgorithm, passwordIterations)
            Dim keyBytes As Byte() = password.GetBytes(keySize \ 8)
            Dim symmetricKey As New RijndaelManaged()

            symmetricKey.Mode = CipherMode.CBC

            Dim encryptor As ICryptoTransform = symmetricKey.CreateEncryptor(keyBytes, initVectorBytes)
            Dim memoryStream As New MemoryStream()
            Dim cryptoStream As New CryptoStream(memoryStream, encryptor, CryptoStreamMode.Write)

            cryptoStream.Write(plainTextBytes, 0, plainTextBytes.Length)
            cryptoStream.FlushFinalBlock()

            Dim cipherTextBytes As Byte() = memoryStream.ToArray()
            memoryStream.Close()
            cryptoStream.Close()

            Dim cipherText As String = Convert.ToBase64String(cipherTextBytes)
            Return cipherText
        Catch ex As Exception
            Return vbNullString
        End Try
    End Function
    Public Function Decrypt(ByVal cipherText As String) As String
        If cipherText = vbNullString Then
            Return vbNullString
            Exit Function
        End If
        Try
            Dim passPhrase As String = "TD6ed83Xa9Q2kx3PWzkLm"
            Dim saltValue As String = "jdKwM42Xq10u"
            Dim hashAlgorithm As String = "SHA1"
            Dim passwordIterations As Integer = 2
            Dim initVector As String = "@1B2c3D4e5F6g7H8"

            Dim keySize As Integer = 256
            ' Convert strings defining encryption key characteristics into byte
            ' arrays. Let us assume that strings only contain ASCII codes.
            ' If strings include Unicode characters, use Unicode, UTF7, or UTF8
            ' encoding.
            Dim initVectorBytes As Byte() = Encoding.ASCII.GetBytes(initVector)
            Dim saltValueBytes As Byte() = Encoding.ASCII.GetBytes(saltValue)

            ' Convert our ciphertext into a byte array.
            Dim cipherTextBytes As Byte() = Convert.FromBase64String(cipherText)

            ' First, we must create a password, from which the key will be 
            ' derived. This password will be generated from the specified 
            ' passphrase and salt value. The password will be created using
            ' the specified hash algorithm. Password creation can be done in
            ' several iterations.
            Dim password As New PasswordDeriveBytes(passPhrase, saltValueBytes, hashAlgorithm, passwordIterations)

            ' Use the password to generate pseudo-random bytes for the encryption
            ' key. Specify the size of the key in bytes (instead of bits).
            Dim keyBytes As Byte() = password.GetBytes(keySize \ 8)

            ' Create uninitialized Rijndael encryption object.
            Dim symmetricKey As New RijndaelManaged()

            ' It is reasonable to set encryption mode to Cipher Block Chaining
            ' (CBC). Use default options for other symmetric key parameters.
            symmetricKey.Mode = CipherMode.CBC

            ' Generate decryptor from the existing key bytes and initialization 
            ' vector. Key size will be defined based on the number of the key 
            ' bytes.
            Dim decryptor As ICryptoTransform = symmetricKey.CreateDecryptor(keyBytes, initVectorBytes)

            ' Define memory stream which will be used to hold encrypted data.
            Dim memoryStream As New MemoryStream(cipherTextBytes)

            ' Define cryptographic stream (always use Read mode for encryption).
            Dim cryptoStream As New CryptoStream(memoryStream, decryptor, CryptoStreamMode.Read)

            ' Since at this point we don't know what the size of decrypted data
            ' will be, allocate the buffer long enough to hold ciphertext;
            ' plaintext is never longer than ciphertext.
            Dim plainTextBytes As Byte() = New Byte(cipherTextBytes.Length - 1) {}

            ' Start decrypting.
            Dim decryptedByteCount As Integer = cryptoStream.Read(plainTextBytes, 0, plainTextBytes.Length)

            ' Close both streams.
            memoryStream.Close()
            cryptoStream.Close()

            ' Convert decrypted data into a string. 
            ' Let us assume that the original plaintext string was UTF8-encoded.
            Dim plainText As String = Encoding.UTF8.GetString(plainTextBytes, 0, decryptedByteCount)

            ' Return decrypted string.   
            Return plainText
        Catch ex As Exception
            Return vbNullString
        End Try
    End Function


    Public Function GetRandom(ByVal Min As Integer, ByVal Max As Integer) As Integer
        Dim Generator As System.Random = New System.Random()
        Return Generator.Next(Min, Max)
    End Function
    Function Reverse(ByVal value As String) As String
        Dim arr() As Char = value.ToCharArray()
        Array.Reverse(arr)
        Return New String(arr)
    End Function
End Module