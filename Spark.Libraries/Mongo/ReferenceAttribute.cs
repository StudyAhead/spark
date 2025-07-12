namespace Spark.Libraries.Mongo
{
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
    public class ReferenceAttribute : Attribute
    {
        /// <summary>
        /// Collection name to reference
        /// </summary>
        public string CollectionName { get; }

        /// <summary>
        /// Local field name in the current document
        /// </summary>
        public string LocalField { get; }

        /// <summary>
        /// Foreign field name in the referenced collection, default is "_id"
        /// </summary>
        public string ForeignField { get; }

        public ReferenceAttribute(string collectionName, string localField, string foreignField = "_id")
        {
            CollectionName = collectionName;
            LocalField = localField;
            ForeignField = foreignField;
        }
    }
}
