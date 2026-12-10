using Tms.Adapter.Core.Models;
using Tms.Adapter.Core.Storage;

namespace Tms.Adapter.CoreTests.Storage;

[TestClass]
public class ResultStorageTests
{
    private const string ObjectId = "123";
    private const string ObjectValue = "321";
    private const string NotExistObjectId = "456";
    private readonly ResultStorage _storage;

    public ResultStorageTests()
    {
        _storage = new ResultStorage();
        _storage.Put(ObjectId, ObjectValue);
    }

    [TestMethod]
    public void GetObjectExist()
    {
        // Act
        var actual = _storage.Get<string>(ObjectId);

        // Assert
        Assert.AreEqual(ObjectValue, actual);
    }

    [TestMethod]
    [ExpectedException(typeof(KeyNotFoundException))]
    public void GetObjectNotExist()
    {
        // Act & Assert
        _storage.Get<string>(NotExistObjectId);
    }

    [TestMethod]
    public void PutObjectNotExist()
    {
        // Arrange
        const string expected = "qwerty";

        // Act
        var actual = _storage.Put(NotExistObjectId, expected);

        // Assert
        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    public void PutObjectExist()
    {
        // Arrange
        const string expected = "qwerty";

        // Act
        var actual = _storage.Put(ObjectId, expected);

        // Assert
        Assert.AreNotEqual(expected, actual);
        Assert.AreEqual(ObjectValue, actual);
    }

    [TestMethod]
    public void RemoveObjectNotExist()
    {
        // Act
        var actual = _storage.Remove<string>(NotExistObjectId);

        // Assert
        Assert.IsNull(actual);
    }

    [TestMethod]
    public void RemoveObjectExist()
    {
        // Act
        var actual = _storage.Remove<string>(ObjectId);

        // Assert
        Assert.AreEqual(ObjectValue, actual);
    }

    [TestMethod]
    public void StartStep_NestedStop_ClearStepContext_AndAddStep()
    {
        var storage = new ResultStorage();
        const string rootId = "root-step";
        const string nestedId = "nested-step";
        const string addedId = "added-step";

        var root = new TestContainer { Id = rootId, DisplayName = "root" };
        var added = new StepResult { DisplayName = "added" };

        storage.Put(rootId, root);
        storage.StartStep(rootId);

        Assert.AreEqual(rootId, storage.GetCurrentStep());
        Assert.AreEqual(rootId, storage.GetRootStep());

        storage.StartStep(nestedId);
        Assert.AreEqual(nestedId, storage.GetCurrentStep());
        Assert.AreEqual(rootId, storage.GetRootStep());

        storage.StopStep();
        Assert.AreEqual(rootId, storage.GetCurrentStep());
        Assert.AreEqual(rootId, storage.GetRootStep());

        storage.AddStep(rootId, addedId, added);
        Assert.AreSame(added, storage.Get<StepResult>(addedId));
        Assert.AreEqual(1, root.Steps.Count);
        Assert.AreSame(added, root.Steps[0]);

        storage.ClearStepContext();
        Assert.IsNull(storage.GetCurrentStep());
        Assert.IsNull(storage.GetRootStep());
    }
}