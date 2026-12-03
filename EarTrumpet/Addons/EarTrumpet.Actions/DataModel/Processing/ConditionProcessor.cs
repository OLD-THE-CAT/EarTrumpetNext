using EarTrumpet.Actions.DataModel.Enum;
using EarTrumpet.Actions.DataModel.Serialization;
using System;
using EarTrumpet.DataModel.WindowsAudio;

namespace EarTrumpet.Actions.DataModel.Processing;

internal class ConditionProcessor
{
    public static bool IsMet(BaseCondition condition)
    {
        if (condition is ProcessCondition)
        {
            var isProcessRunning = ProcessWatcher.IsRunning(((ProcessCondition)condition).Text);
            switch (((ProcessCondition)condition).Option)
            {
                case ProcessStateKind.Running:
                    return isProcessRunning;
                case ProcessStateKind.NotRunning:
                    return !isProcessRunning;
                default:
                    throw new NotImplementedException();
            }
        }
        else if (condition is DefaultDeviceCondition)
        {
            var device = ((DefaultDeviceCondition)condition).Device;
            var mgr = WindowsAudioFactory.Create(ActionProcessor.GetKind(device));

            // By id, or by name if Windows gave the device a new id (Device.Matches).
            var isDeviceCurrentlyDefault = device != null && device.Matches(mgr.Default);
            switch (((DefaultDeviceCondition)condition).Option)
            {
                case ComparisonBoolKind.Is:
                    return isDeviceCurrentlyDefault;
                case ComparisonBoolKind.IsNot:
                    return !isDeviceCurrentlyDefault;
                default:
                    throw new NotImplementedException();
            }
        }
        else if (condition is VariableCondition)
        {
            return (EarTrumpetActionsAddon.Current.LocalVariables[((VariableCondition)condition).Text] == (((VariableCondition)condition).Value == BoolValue.True));
        }
        throw new NotImplementedException();
    }
}
