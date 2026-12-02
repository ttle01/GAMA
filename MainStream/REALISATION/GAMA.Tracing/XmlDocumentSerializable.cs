using System.IO;
using System.Xml;
using System.Xml.Serialization;

namespace GAMA.Tracing
{
    /// <summary>
    /// Base class for the xml extension classess. 
    /// It offers serialization and deserialization functionalities to the derived classes.
    /// </summary>
    /// <typeparam name="T">Derrived class type</typeparam>
    [System.SerializableAttribute()]
    public class XmlDocumentSerializable<T>
    {
        /// <summary>
        /// Serialize the object to XmlDocument
        /// </summary>
        /// <returns></returns>
        public XmlDocument Serialize()
        {
            // Create serializer object
            XmlSerializer xmlSerializer = new XmlSerializer(typeof(T));
            XmlDocument xmlDocument = new XmlDocument();

            // Serialize the object into XmlDocument
            using (MemoryStream memoryStream = new MemoryStream())
            {
                xmlSerializer.Serialize(memoryStream, this);
                memoryStream.Position = 0;
                xmlDocument.Load(memoryStream);
            }

            return xmlDocument;
        }

        /// <summary>
        /// Serialize the object to XmlDocument
        /// </summary>
        /// <returns></returns>
        public static XmlDocument Serialize(T instance)
        {
            // Create serializer object
            XmlSerializer xmlSerializer = new XmlSerializer(typeof(T));
            XmlDocument xmlDocument = new XmlDocument();

            // Serialize the object into XmlDocument
            using (MemoryStream memoryStream = new MemoryStream())
            {
                xmlSerializer.Serialize(memoryStream, instance);
                memoryStream.Position = 0;
                xmlDocument.Load(memoryStream);
            }

            return xmlDocument;
        }

        /// <summary>
        /// Deserialize the XmlDocument to instance of T class
        /// </summary>
        /// <param name="xmlDocument">Already serialized T instance</param>
        /// <returns></returns>
        static public T Deserialize(XmlDocument xmlDocument)
        {
            // Create serializer object
            XmlSerializer xmlSerializer = new XmlSerializer(typeof(T));

            // Deserialize the XmlDocument to an instance of T class
            using (MemoryStream memoryStream = new MemoryStream())
            {
                xmlDocument.Save(memoryStream);
                memoryStream.Position = 0;
                return (T)xmlSerializer.Deserialize(memoryStream);
            }
        }

        /// <summary>
        /// Deserialize the XmlDocument to instance of T class
        /// </summary>
        /// <param name="xmlString">Already serialized T instance</param>
        /// <returns></returns>
        static public T Deserialize(string xmlString)
        {
            XmlDocument doc = new XmlDocument();
            doc.LoadXml(xmlString);

            return Deserialize(doc);
        }

    }
}
