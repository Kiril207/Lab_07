using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using AnimalLibrary;

namespace AnimalReflectionApp
{
   
    class Program
    {
        
        static void Main(string[] args)
        {
            Console.WriteLine("Animal Library Reflection XML Generator");

           
            XDocument xmlDocument = GenerateClassDiagramXml(); //generate XML representation

            
            string filePath = "AnimalClassDiagram.xml";//save to file
            xmlDocument.Save(filePath);

            Console.WriteLine($"XML representation saved to: {filePath}");
            Console.WriteLine("\nGenerated XML Content:");
            Console.WriteLine(xmlDocument.ToString());

            Console.WriteLine("\nPress any key to exit...");
            Console.ReadKey();
        }

       
        private static XDocument GenerateClassDiagramXml()
        {
            
            Assembly animalAssembly = typeof(Animal).Assembly;//get the assembly containing our animal classes

         
            XElement root = new XElement("ClassDiagram",   //create root element
                new XAttribute("GeneratedAt", DateTime.Now),
                new XAttribute("Assembly", animalAssembly.FullName)
            );

            
            Type[] allTypes = animalAssembly.GetTypes();//get all types from the assembly

            
            var enums = allTypes.Where(t => t.IsEnum && t.Namespace == "AnimalLibrary");//process enums first
            foreach (var enumType in enums)
            {
                root.Add(CreateEnumElement(enumType));
            }

            
            var classes = allTypes.Where(t => t.IsClass && t.Namespace == "AnimalLibrary");//process classes
            foreach (var classType in classes)
            {
                root.Add(CreateClassElement(classType));
            }

            return new XDocument(new XDeclaration("1.0", "utf-8", "yes"), root);
        }

        
        private static XElement CreateEnumElement(Type enumType)
        {
            XElement enumElement = new XElement("Enum",
                new XAttribute("Name", enumType.Name),
                new XAttribute("FullName", enumType.FullName)
            );

            
            enumElement.Add(GetCustomAttributesElement(enumType));//add custom attributes

            
            var values = enumType.GetEnumValues();//add enum values
            foreach (var value in values)
            {
                XElement valueElement = new XElement("Value",
                    new XAttribute("Name", value.ToString()),
                    new XAttribute("Value", (int)value)
                );

                
                FieldInfo fieldInfo = enumType.GetField(value.ToString());//get field info for the enum value to check for attributes
                valueElement.Add(GetCustomAttributesElement(fieldInfo));

                enumElement.Add(valueElement);
            }

            return enumElement;
        }

        
        private static XElement CreateClassElement(Type classType)
        {
            XElement classElement = new XElement("Class",
                new XAttribute("Name", classType.Name),
                new XAttribute("FullName", classType.FullName),
                new XAttribute("IsAbstract", classType.IsAbstract)
            );

           
            if (classType.BaseType != null && classType.BaseType != typeof(object)) //add inheritance information
            {
                classElement.Add(new XElement("InheritsFrom", classType.BaseType.Name));
            }

           
            classElement.Add(GetCustomAttributesElement(classType)); //add custom attributes

            
            var properties = classType.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);//add properties
            if (properties.Any())
            {
                XElement propertiesElement = new XElement("Properties");
                foreach (var property in properties)
                {
                    XElement propertyElement = new XElement("Property",
                        new XAttribute("Name", property.Name),
                        new XAttribute("Type", property.PropertyType.Name)
                    );
                    propertyElement.Add(GetCustomAttributesElement(property));
                    propertiesElement.Add(propertyElement);
                }
                classElement.Add(propertiesElement);
            }

        
            var methods = classType.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)    //add methods
                                 .Where(m => !m.IsSpecialName); //exclude property getters/setters
            if (methods.Any())
            {
                XElement methodsElement = new XElement("Methods");
                foreach (var method in methods)
                {
                    XElement methodElement = new XElement("Method",
                        new XAttribute("Name", method.Name),
                        new XAttribute("ReturnType", method.ReturnType.Name),
                        new XAttribute("IsAbstract", method.IsAbstract)
                    );
                    methodElement.Add(GetCustomAttributesElement(method));
                    methodsElement.Add(methodElement);
                }
                classElement.Add(methodsElement);
            }

            return classElement;
        }

        
        private static XElement GetCustomAttributesElement(MemberInfo member)
        {
            XElement attributesElement = new XElement("CustomAttributes");

            var customAttributes = member.GetCustomAttributes(true);
            foreach (var attribute in customAttributes)
            {
                if (attribute is CommentAttribute commentAttr)
                {
                    attributesElement.Add(new XElement("Comment", commentAttr.Comment));
                }
                else if (attribute.GetType() != typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute))
                {
                   
                    attributesElement.Add(new XElement("Attribute", //include other non-compiler generated attributes
                        new XAttribute("Type", attribute.GetType().Name)));
                }
            }

            return attributesElement.HasElements ? attributesElement : null;
        }
    }
}


