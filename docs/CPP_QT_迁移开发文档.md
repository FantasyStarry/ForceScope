# ForceScope C++/Qt 迁移开发文档

## 文档概述

本文档详细说明如何将 ForceScope 项目从 C# WPF 技术栈迁移到 C++/Qt 技术栈，包括功能映射、技术实现、代码示例和开发注意事项。

---

## 1. 技术栈对比

### 1.1 框架对比

| 功能 | C# WPF | C++ Qt |
|:----|:----|:----|
| UI 框架 | WPF | Qt Widgets / Qt Quick |
| 数据绑定 | XAML 绑定 | Qt 信号槽 / QML 绑定 |
| 串口通信 | System.IO.Ports | QSerialPort |
| 图表库 | ScottPlot | QCustomPlot / Qt Charts |
| 多线程 | Task/async | QThread / QThreadPool |
| 定时器 | DispatcherTimer | QTimer |
| 属性系统 | INotifyPropertyChanged | QObject + Q_PROPERTY |
| 命令模式 | ICommand | 自定义 Command 类 / 信号槽 |

### 1.2 推荐技术选型

**UI 框架**: Qt Widgets (桌面应用)
- 更接近 WPF 的编程模型
- 成熟的控件库
- 易于实现科技感 UI

**图表库**: QCustomPlot
- 高性能实时绘图
- 类似 ScottPlot 的 API
- 支持自定义样式

**构建系统**: CMake
- 跨平台支持
- 现代化构建工具
- 易于集成第三方库

---

## 2. 项目结构映射

### 2.1 C# WPF 项目结构

```
ForceScope/
├── Models/              # 数据模型
├── ViewModels/          # 视图模型
├── Views/               # 视图
├── Services/            # 服务层
├── Controls/            # 自定义控件
├── Constants/           # 常量
├── Converters/          # 转换器
├── Styles/              # 样式
└── Exceptions/          # 异常
```

### 2.2 C++/Qt 项目结构

```
ForceScopeQt/
├── src/
│   ├── models/          # 数据模型
│   ├── viewmodels/      # 视图模型
│   ├── views/           # 视图
│   ├── services/        # 服务层
│   ├── controls/        # 自定义控件
│   ├── constants/       # 常量
│   └── utils/           # 工具类
├── include/
│   ├── models/
│   ├── viewmodels/
│   ├── views/
│   ├── services/
│   ├── controls/
│   ├── constants/
│   └── utils/
├── resources/           # 资源文件
│   ├── styles/
│   ├── icons/
│   └── images/
├── tests/               # 单元测试
├── CMakeLists.txt       # 主构建文件
└── README.md
```

---

## 3. 数据模型层 (Models)

### 3.1 ConfigData → ConfigData

**C# 实现**:
```csharp
public partial class ConfigData : ObservableObject
{
    [ObservableProperty]
    private int _powerOnClearSwitch;
    [ObservableProperty]
    private bool _powerOnClearSwitchDirty;
    // ...
}
```

**C++/Qt 实现**:

```cpp
// include/models/ConfigData.h
#ifndef CONFIGDATA_H
#define CONFIGDATA_H

#include <QObject>
#include <QMap>

class ConfigData : public QObject
{
    Q_OBJECT
    Q_PROPERTY(int powerOnClearSwitch READ powerOnClearSwitch WRITE setPowerOnClearSwitch NOTIFY powerOnClearSwitchChanged)
    Q_PROPERTY(bool powerOnClearSwitchDirty READ powerOnClearSwitchDirty WRITE setPowerOnClearSwitchDirty NOTIFY powerOnClearSwitchDirtyChanged)
    // ... 其他属性

public:
    explicit ConfigData(QObject *parent = nullptr);

    // Getters
    int powerOnClearSwitch() const { return m_powerOnClearSwitch; }
    bool powerOnClearSwitchDirty() const { return m_powerOnClearSwitchDirty; }
    // ... 其他 getter

    // Setters
    void setPowerOnClearSwitch(int value);
    void setPowerOnClearSwitchDirty(bool value);
    // ... 其他 setter

    // 公共方法
    void clearDirtyFlags();
    bool hasAnyChanges() const { return m_hasAnyChanges; }

signals:
    void powerOnClearSwitchChanged();
    void powerOnClearSwitchDirtyChanged();
    void hasAnyChangesChanged();
    // ... 其他信号

private:
    void updateHasAnyChanges();

    // 清零与跟踪设置
    int m_powerOnClearSwitch = 0;
    bool m_powerOnClearSwitchDirty = false;
    int m_powerOnClearRange = 500;
    bool m_powerOnClearRangeDirty = false;
    int m_zeroTrackingSwitch = 0;
    bool m_zeroTrackingSwitchDirty = false;
    int m_zeroTrackingRange = 10;
    bool m_zeroTrackingRangeDirty = false;

    // 滤波与稳定设置
    int m_stabilityCondition = 2;
    bool m_stabilityConditionDirty = false;
    int m_kalmanFilterLevel = 0;
    bool m_kalmanFilterLevelDirty = false;
    int m_arithmeticFilterLevel = 1008;
    bool m_arithmeticFilterLevelDirty = false;
    int m_firFilterLevel = 0;
    bool m_firFilterLevelDirty = false;

    // 系统信息
    int m_firmwareVersion = 0;

    // 采集设置
    int m_acquisitionSpeed = 1;
    bool m_acquisitionSpeedDirty = false;
    int m_forceUnit = 5;
    bool m_forceUnitDirty = false;
    int m_torqueUnit = 7;
    bool m_torqueUnitDirty = false;
    int m_forceDecimalPlaces = 2;
    bool m_forceDecimalPlacesDirty = false;
    int m_torqueDecimalPlaces = 3;
    bool m_torqueDecimalPlacesDirty = false;

    // 温度补偿
    int m_temperatureCompensationSwitch = 0;
    bool m_temperatureCompensationSwitchDirty = false;

    // 通信协议设置
    int m_rs485Protocol = 1;
    bool m_rs485ProtocolDirty = false;
    int m_rs485BaudRate = 6;
    bool m_rs485BaudRateDirty = false;
    int m_modbusDataFormat = 0;
    bool m_modbusDataFormatDirty = false;
    int m_modbusPacketInterval = 2;
    bool m_modbusPacketIntervalDirty = false;
    int m_modbusSlaveAddress = 1;
    bool m_modbusSlaveAddressDirty = false;
    int m_activeUploadInterval = 10;
    bool m_activeUploadIntervalDirty = false;

    // 修正系数设置
    int m_correctionK1 = 0;
    bool m_correctionK1Dirty = false;
    int m_correctionK2 = 0;
    bool m_correctionK2Dirty = false;
    int m_correctionK3 = 0;
    bool m_correctionK3Dirty = false;
    int m_correctionK4 = 0;
    bool m_correctionK4Dirty = false;
    int m_correctionK5 = 0;
    bool m_correctionK5Dirty = false;
    int m_correctionK6 = 0;
    bool m_correctionK6Dirty = false;

    bool m_hasAnyChanges = false;
};

#endif // CONFIGDATA_H
```

```cpp
// src/models/ConfigData.cpp
#include "ConfigData.h"

ConfigData::ConfigData(QObject *parent)
    : QObject(parent)
{
}

void ConfigData::setPowerOnClearSwitch(int value)
{
    if (m_powerOnClearSwitch != value) {
        m_powerOnClearSwitch = value;
        emit powerOnClearSwitchChanged();
    }
}

void ConfigData::setPowerOnClearSwitchDirty(bool value)
{
    if (m_powerOnClearSwitchDirty != value) {
        m_powerOnClearSwitchDirty = value;
        emit powerOnClearSwitchDirtyChanged();
        updateHasAnyChanges();
    }
}

void ConfigData::clearDirtyFlags()
{
    m_powerOnClearSwitchDirty = false;
    m_powerOnClearRangeDirty = false;
    m_zeroTrackingSwitchDirty = false;
    m_zeroTrackingRangeDirty = false;
    m_stabilityConditionDirty = false;
    m_kalmanFilterLevelDirty = false;
    m_arithmeticFilterLevelDirty = false;
    m_firFilterLevelDirty = false;
    m_acquisitionSpeedDirty = false;
    m_forceUnitDirty = false;
    m_torqueUnitDirty = false;
    m_forceDecimalPlacesDirty = false;
    m_torqueDecimalPlacesDirty = false;
    m_temperatureCompensationSwitchDirty = false;
    m_rs485ProtocolDirty = false;
    m_rs485BaudRateDirty = false;
    m_modbusDataFormatDirty = false;
    m_modbusPacketIntervalDirty = false;
    m_modbusSlaveAddressDirty = false;
    m_activeUploadIntervalDirty = false;
    m_correctionK1Dirty = false;
    m_correctionK2Dirty = false;
    m_correctionK3Dirty = false;
    m_correctionK4Dirty = false;
    m_correctionK5Dirty = false;
    m_correctionK6Dirty = false;

    updateHasAnyChanges();
}

void ConfigData::updateHasAnyChanges()
{
    bool hasChanges = m_powerOnClearSwitchDirty ||
                      m_powerOnClearRangeDirty ||
                      m_zeroTrackingSwitchDirty ||
                      m_zeroTrackingRangeDirty ||
                      m_stabilityConditionDirty ||
                      m_kalmanFilterLevelDirty ||
                      m_arithmeticFilterLevelDirty ||
                      m_firFilterLevelDirty ||
                      m_acquisitionSpeedDirty ||
                      m_forceUnitDirty ||
                      m_torqueUnitDirty ||
                      m_forceDecimalPlacesDirty ||
                      m_torqueDecimalPlacesDirty ||
                      m_temperatureCompensationSwitchDirty ||
                      m_rs485ProtocolDirty ||
                      m_rs485BaudRateDirty ||
                      m_modbusDataFormatDirty ||
                      m_modbusPacketIntervalDirty ||
                      m_modbusSlaveAddressDirty ||
                      m_activeUploadIntervalDirty ||
                      m_correctionK1Dirty ||
                      m_correctionK2Dirty ||
                      m_correctionK3Dirty ||
                      m_correctionK4Dirty ||
                      m_correctionK5Dirty ||
                      m_correctionK6Dirty;

    if (m_hasAnyChanges != hasChanges) {
        m_hasAnyChanges = hasChanges;
        emit hasAnyChangesChanged();
    }
}

// ... 其他 setter 实现
```

### 3.2 ConnectionStatus → ConnectionStatus

**C# 实现**:
```csharp
public enum ConnectionStatus
{
    Disconnected,
    Connecting,
    Connected,
    Error
}
```

**C++/Qt 实现**:

```cpp
// include/constants/ConnectionStatus.h
#ifndef CONNECTIONSTATUS_H
#define CONNECTIONSTATUS_H

enum class ConnectionStatus
{
    Disconnected,
    Connecting,
    Connected,
    Error
};

#endif // CONNECTIONSTATUS_H
```

### 3.3 DecouplingMatrix → DecouplingMatrix

**C++/Qt 实现**:

```cpp
// include/models/DecouplingMatrix.h
#ifndef DECOUPLINGMATRIX_H
#define DECOUPLINGMATRIX_H

#include <QObject>
#include <QVector>

class DecouplingMatrix : public QObject
{
    Q_OBJECT

public:
    explicit DecouplingMatrix(QObject *parent = nullptr);

    // 索引器访问
    int getValue(int row, int col) const;
    void setValue(int row, int col, int value);

    // 矩阵操作
    QVector<QVector<int>> getMatrix() const;
    void setMatrix(const QVector<QVector<int>> &matrix);

    // 重置为单位矩阵
    void reset();

signals:
    void valueChanged(int row, int col);

private:
    QVector<QVector<int>> m_values;
};

#endif // DECOUPLINGMATRIX_H
```

```cpp
// src/models/DecouplingMatrix.cpp
#include "DecouplingMatrix.h"

DecouplingMatrix::DecouplingMatrix(QObject *parent)
    : QObject(parent)
{
    m_values.resize(6);
    for (auto &row : m_values) {
        row.resize(6);
    }
    reset();
}

int DecouplingMatrix::getValue(int row, int col) const
{
    if (row < 0 || row >= 6 || col < 0 || col >= 6) {
        return 0;
    }
    return m_values[row][col];
}

void DecouplingMatrix::setValue(int row, int col, int value)
{
    if (row < 0 || row >= 6 || col < 0 || col >= 6) {
        return;
    }

    if (m_values[row][col] != value) {
        m_values[row][col] = value;
        emit valueChanged(row, col);
    }
}

QVector<QVector<int>> DecouplingMatrix::getMatrix() const
{
    return m_values;
}

void DecouplingMatrix::setMatrix(const QVector<QVector<int>> &matrix)
{
    if (matrix.size() != 6) {
        return;
    }

    for (const auto &row : matrix) {
        if (row.size() != 6) {
            return;
        }
    }

    for (int i = 0; i < 6; ++i) {
        for (int j = 0; j < 6; ++j) {
            setValue(i, j, matrix[i][j]);
        }
    }
}

void DecouplingMatrix::reset()
{
    for (int i = 0; i < 6; ++i) {
        for (int j = 0; j < 6; ++j) {
            setValue(i, j, (i == j) ? 1 : 0);
        }
    }
}
```

### 3.4 SensorChannelData → SensorChannelData

**C++/Qt 实现**:

```cpp
// include/models/SensorChannelData.h
#ifndef SENSORCHANNELDATA_H
#define SENSORCHANNELDATA_H

#include <QObject>
#include <QString>

class SensorChannelData : public QObject
{
    Q_OBJECT
    Q_PROPERTY(QString channelName READ channelName CONSTANT)
    Q_PROPERTY(double value READ value WRITE setValue NOTIFY valueChanged)
    Q_PROPERTY(QString valueDisplay READ valueDisplay NOTIFY valueChanged)
    Q_PROPERTY(QString unit READ unit WRITE setUnit NOTIFY unitChanged)
    Q_PROPERTY(double mvPerV READ mvPerV WRITE setMvPerV NOTIFY mvPerVChanged)
    Q_PROPERTY(QString mvPerVDisplay READ mvPerVDisplay NOTIFY mvPerVChanged)
    Q_PROPERTY(quint16 lAddress READ lAddress CONSTANT)
    Q_PROPERTY(quint16 mvVLAddress READ mvVLAddress CONSTANT)

public:
    explicit SensorChannelData(QObject *parent = nullptr);

    // Getters
    QString channelName() const { return m_channelName; }
    double value() const { return m_value; }
    QString valueDisplay() const;
    QString unit() const { return m_unit; }
    double mvPerV() const { return m_mvPerV; }
    QString mvPerVDisplay() const;
    quint16 lAddress() const { return m_lAddress; }
    quint16 mvVLAddress() const { return m_mvVLAddress; }

    // Setters
    void setChannelName(const QString &name);
    void setValue(double value);
    void setUnit(const QString &unit);
    void setMvPerV(double mvPerV);

    // 批量更新
    void updateValues(double value, double mvPerV);

signals:
    void valueChanged();
    void unitChanged();
    void mvPerVChanged();

private:
    QString m_channelName;
    double m_value = 0.0;
    QString m_unit;
    double m_mvPerV = 0.0;
    quint16 m_lAddress = 0;
    quint16 m_mvVLAddress = 0;

    mutable QString m_cachedValueString;
    mutable QString m_cachedMvPerVString;
    bool m_suppressNotifications = false;
};

#endif // SENSORCHANNELDATA_H
```

```cpp
// src/models/SensorChannelData.cpp
#include "SensorChannelData.h"
#include <cmath>

SensorChannelData::SensorChannelData(QObject *parent)
    : QObject(parent)
{
}

void SensorChannelData::setChannelName(const QString &name)
{
    if (m_channelName != name) {
        m_channelName = name;
    }
}

void SensorChannelData::setValue(double value)
{
    if (std::abs(m_value - value) > 1e-9) {
        m_value = value;
        m_cachedValueString.clear();
        if (!m_suppressNotifications) {
            emit valueChanged();
        }
    }
}

QString SensorChannelData::valueDisplay() const
{
    if (m_cachedValueString.isEmpty()) {
        m_cachedValueString = QString::number(m_value, 'f', 0);
    }
    return m_cachedValueString;
}

void SensorChannelData::setUnit(const QString &unit)
{
    if (m_unit != unit) {
        m_unit = unit;
        if (!m_suppressNotifications) {
            emit unitChanged();
        }
    }
}

void SensorChannelData::setMvPerV(double mvPerV)
{
    if (std::abs(m_mvPerV - mvPerV) > 1e-9) {
        m_mvPerV = mvPerV;
        m_cachedMvPerVString.clear();
        if (!m_suppressNotifications) {
            emit mvPerVChanged();
        }
    }
}

QString SensorChannelData::mvPerVDisplay() const
{
    if (m_cachedMvPerVString.isEmpty()) {
        m_cachedMvPerVString = QString::number(m_mvPerV, 'f', 0);
    }
    return m_cachedMvPerVString;
}

void SensorChannelData::updateValues(double value, double mvPerV)
{
    bool valueChanged = std::abs(m_value - value) > 1e-9;
    bool mvPerVChanged = std::abs(m_mvPerV - mvPerV) > 1e-9;

    if (!valueChanged && !mvPerVChanged) {
        return;
    }

    m_suppressNotifications = true;

    if (valueChanged) {
        m_value = value;
        m_cachedValueString.clear();
    }

    if (mvPerVChanged) {
        m_mvPerV = mvPerV;
        m_cachedMvPerVString.clear();
    }

    m_suppressNotifications = false;

    emit valueChanged();
    emit mvPerVChanged();
}
```

### 3.5 SerialPortConfig → SerialPortConfig

**C++/Qt 实现**:

```cpp
// include/models/SerialPortConfig.h
#ifndef SERIALPORTCONFIG_H
#define SERIALPORTCONFIG_H

#include <QString>
#include <QSerialPort>

class SerialPortConfig
{
public:
    SerialPortConfig();

    QString portName() const { return m_portName; }
    void setPortName(const QString &name) { m_portName = name; }

    qint32 baudRate() const { return m_baudRate; }
    void setBaudRate(qint32 rate) { m_baudRate = rate; }

    QSerialPort::DataBits dataBits() const { return m_dataBits; }
    void setDataBits(QSerialPort::DataBits bits) { m_dataBits = bits; }

    QSerialPort::StopBits stopBits() const { return m_stopBits; }
    void setStopBits(QSerialPort::StopBits bits) { m_stopBits = bits; }

    QSerialPort::Parity parity() const { return m_parity; }
    void setParity(QSerialPort::Parity parity) { m_parity = parity; }

    quint8 slaveAddress() const { return m_slaveAddress; }
    void setSlaveAddress(quint8 address) { m_slaveAddress = address; }

private:
    QString m_portName = "COM1";
    qint32 m_baudRate = QSerialPort::Baud9600;
    QSerialPort::DataBits m_dataBits = QSerialPort::Data8;
    QSerialPort::StopBits m_stopBits = QSerialPort::OneStop;
    QSerialPort::Parity m_parity = QSerialPort::NoParity;
    quint8 m_slaveAddress = 1;
};

#endif // SERIALPORTCONFIG_H
```

---

## 4. 服务层 (Services)

### 4.1 IModbusService → IModbusService

**C++/Qt 接口定义**:

```cpp
// include/services/IModbusService.h
#ifndef IMODBUSSERVICE_H
#define IMODBUSSERVICE_H

#include <QObject>
#include <QVector>
#include "models/SerialPortConfig.h"
#include "constants/ConnectionStatus.h"

class IModbusService : public QObject
{
    Q_OBJECT

public:
    virtual ~IModbusService() = default;

    virtual bool isConnected() const = 0;
    virtual quint8 slaveAddress() const = 0;
    virtual void setSlaveAddress(quint8 address) = 0;

    // 连接管理
    virtual void connectAsync(const SerialPortConfig &config) = 0;
    virtual void disconnectAsync() = 0;

    // 数据读取
    virtual QVector<quint16> readHoldingRegisters(quint16 startAddress, quint16 numberOfPoints) = 0;
    virtual QVector<bool> readCoils(quint16 startAddress, quint16 numberOfPoints) = 0;

    // 数据写入
    virtual void writeSingleRegister(quint16 registerAddress, quint16 value) = 0;
    virtual void writeSingleCoil(quint16 coilAddress, bool value) = 0;
    virtual void writeMultipleRegisters(quint16 startAddress, const QVector<quint16> &values) = 0;

    // 读写控制
    virtual void pauseReading() = 0;
    virtual void resumeReading() = 0;

    // 特殊功能
    virtual void clearChannel(int channel) = 0;
    virtual QVector<QVector<int>> readDecouplingMatrix() = 0;
    virtual void writeDecouplingMatrix(const QVector<QVector<int>> &matrix) = 0;
    virtual int readConfigParameter(quint16 address) = 0;
    virtual void writeConfigParameter(quint16 address, int value) = 0;
    virtual void saveConfigParameters() = 0;

signals:
    void connectionStatusChanged(ConnectionStatus status);
    void errorOccurred(const QString &message);
};

#endif // IMODBUSSERVICE_H
```

### 4.2 ModbusService → ModbusService

**C++/Qt 实现**:

```cpp
// include/services/ModbusService.h
#ifndef MODBUSSERVICE_H
#define MODBUSSERVICE_H

#include "IModbusService.h"
#include <QSerialPort>
#include <QMutex>
#include <QTimer>
#include <QElapsedTimer>

class ModbusService : public IModbusService
{
    Q_OBJECT

public:
    explicit ModbusService(QObject *parent = nullptr);
    ~ModbusService() override;

    // IModbusService 接口实现
    bool isConnected() const override;
    quint8 slaveAddress() const override;
    void setSlaveAddress(quint8 address) override;

    void connectAsync(const SerialPortConfig &config) override;
    void disconnectAsync() override;

    QVector<quint16> readHoldingRegisters(quint16 startAddress, quint16 numberOfPoints) override;
    QVector<bool> readCoils(quint16 startAddress, quint16 numberOfPoints) override;

    void writeSingleRegister(quint16 registerAddress, quint16 value) override;
    void writeSingleCoil(quint16 coilAddress, bool value) override;
    void writeMultipleRegisters(quint16 startAddress, const QVector<quint16> &values) override;

    void pauseReading() override;
    void resumeReading() override;

    void clearChannel(int channel) override;
    QVector<QVector<int>> readDecouplingMatrix() override;
    void writeDecouplingMatrix(const QVector<QVector<int>> &matrix) override;
    int readConfigParameter(quint16 address) override;
    void writeConfigParameter(quint16 address, int value) override;
    void saveConfigParameters() override;

private:
    // CRC16 计算
    static quint16 calculateCrc16(const QByteArray &data, int offset, int length);

    // 构建请求帧
    static QByteArray buildReadRequest(quint8 slaveAddress, quint16 startAddress, quint16 count);
    static QByteArray buildWriteSingleRegisterRequest(quint8 slaveAddress, quint16 address, quint16 value);
    static QByteArray buildWriteMultipleRegistersRequest(quint8 slaveAddress, quint16 startAddress, const QVector<quint16> &values);
    static QByteArray buildWriteTwoRegistersRequest(quint8 slaveAddress, quint16 startAddress, int value);

    // 发送和接收
    QByteArray sendRequest(const QByteArray &request, int expectedLength);

    // 保存参数到设备
    void saveParametersToDevice();

    QSerialPort *m_serialPort = nullptr;
    quint8 m_slaveAddress = 1;
    QMutex m_mutex;
    bool m_isDisconnecting = false;
    bool m_isReadingPaused = false;
};

#endif // MODBUSSERVICE_H
```

```cpp
// src/services/ModbusService.cpp
#include "ModbusService.h"
#include "constants/AppConstants.h"
#include <QThread>
#include <QDebug>

ModbusService::ModbusService(QObject *parent)
    : IModbusService(parent)
{
}

ModbusService::~ModbusService()
{
    disconnectAsync();
}

bool ModbusService::isConnected() const
{
    return m_serialPort && m_serialPort->isOpen();
}

quint8 ModbusService::slaveAddress() const
{
    return m_slaveAddress;
}

void ModbusService::setSlaveAddress(quint8 address)
{
    m_slaveAddress = address;
}

void ModbusService::connectAsync(const SerialPortConfig &config)
{
    QMutexLocker locker(&m_mutex);

    emit connectionStatusChanged(ConnectionStatus::Connecting);
    m_isDisconnecting = false;

    // 关闭现有连接
    if (m_serialPort && m_serialPort->isOpen()) {
        m_serialPort->close();
        m_serialPort->deleteLater();
        m_serialPort = nullptr;
    }

    m_serialPort = new QSerialPort(this);
    m_serialPort->setPortName(config.portName());
    m_serialPort->setBaudRate(config.baudRate());
    m_serialPort->setDataBits(config.dataBits());
    m_serialPort->setStopBits(config.stopBits());
    m_serialPort->setParity(config.parity());
    m_serialPort->setReadBufferSize(4096);

    if (m_serialPort->open(QIODevice::ReadWrite)) {
        emit connectionStatusChanged(ConnectionStatus::Connected);
    } else {
        emit connectionStatusChanged(ConnectionStatus::Error);
        emit errorOccurred(m_serialPort->errorString());
    }
}

void ModbusService::disconnectAsync()
{
    m_isDisconnecting = true;

    QMutexLocker locker(&m_mutex);

    if (m_serialPort) {
        if (m_serialPort->isOpen()) {
            m_serialPort->clear();
            m_serialPort->close();
        }
        m_serialPort->deleteLater();
        m_serialPort = nullptr;
    }

    emit connectionStatusChanged(ConnectionStatus::Disconnected);
}

QVector<quint16> ModbusService::readHoldingRegisters(quint16 startAddress, quint16 numberOfPoints)
{
    if (m_isDisconnecting || m_isReadingPaused) {
        throw std::runtime_error("未连接到设备或读取被暂停");
    }

    QMutexLocker locker(&m_mutex);

    if (!m_serialPort || !m_serialPort->isOpen() || m_isDisconnecting || m_isReadingPaused) {
        throw std::runtime_error("未连接到设备或读取被暂停");
    }

    QByteArray request = buildReadRequest(m_slaveAddress, startAddress, numberOfPoints);
    int expectedLength = 3 + numberOfPoints * 2 + 2;

    QByteArray response = sendRequest(request, expectedLength);

    if (response.size() < expectedLength) {
        throw std::runtime_error("响应数据不完整");
    }

    if (static_cast<quint8>(response[0]) != m_slaveAddress) {
        throw std::runtime_error("从机地址不匹配");
    }

    if (static_cast<quint8>(response[1]) != 0x03) {
        throw std::runtime_error("功能码错误");
    }

    // CRC 校验
    quint16 receivedCrc = (static_cast<quint8>(response[response.size() - 1]) << 8) |
                          static_cast<quint8>(response[response.size() - 2]);
    quint16 calculatedCrc = calculateCrc16(response, 0, response.size() - 2);

    if (receivedCrc != calculatedCrc) {
        throw std::runtime_error("CRC 校验失败");
    }

    QVector<quint16> result(numberOfPoints);
    for (int i = 0; i < numberOfPoints; ++i) {
        result[i] = (static_cast<quint8>(response[3 + i * 2]) << 8) |
                    static_cast<quint8>(response[3 + i * 2 + 1]);
    }

    return result;
}

QByteArray ModbusService::sendRequest(const QByteArray &request, int expectedLength)
{
    m_serialPort->clear();
    m_serialPort->write(request);

    if (!m_serialPort->waitForBytesWritten(AppConstants::Modbus::DefaultWriteTimeoutMs)) {
        throw std::runtime_error("写入超时");
    }

    QByteArray response;
    QElapsedTimer timer;
    timer.start();

    while (response.size() < expectedLength && timer.elapsed() < m_serialPort->readTimeout()) {
        if (m_serialPort->waitForReadyRead(10)) {
            response.append(m_serialPort->readAll());
        }
    }

    return response;
}

quint16 ModbusService::calculateCrc16(const QByteArray &data, int offset, int length)
{
    quint16 crc = 0xFFFF;
    for (int i = offset; i < offset + length; ++i) {
        crc ^= static_cast<quint8>(data[i]);
        for (int j = 0; j < 8; ++j) {
            if (crc & 0x0001) {
                crc >>= 1;
                crc ^= 0xA001;
            } else {
                crc >>= 1;
            }
        }
    }
    return crc;
}

QByteArray ModbusService::buildReadRequest(quint8 slaveAddress, quint16 startAddress, quint16 count)
{
    QByteArray request(8, 0);
    request[0] = slaveAddress;
    request[1] = 0x03; // 读保持寄存器
    request[2] = (startAddress >> 8) & 0xFF;
    request[3] = startAddress & 0xFF;
    request[4] = (count >> 8) & 0xFF;
    request[5] = count & 0xFF;

    quint16 crc = calculateCrc16(request, 0, 6);
    request[6] = crc & 0xFF;
    request[7] = (crc >> 8) & 0xFF;

    return request;
}

void ModbusService::pauseReading()
{
    m_isReadingPaused = true;
}

void ModbusService::resumeReading()
{
    m_isReadingPaused = false;
}

void ModbusService::clearChannel(int channel)
{
    if (channel < 1 || channel > 7) {
        throw std::invalid_argument("通道号必须是1-7");
    }

    pauseReading();
    QThread::msleep(AppConstants::Modbus::ClearChannelWaitTimeMs);

    try {
        QMutexLocker locker(&m_mutex);

        if (!m_serialPort || !m_serialPort->isOpen()) {
            throw std::runtime_error("未连接到设备");
        }

        quint16 address = AppConstants::SensorRegisters::ClearFunctionAddress;
        quint16 count = 2;
        quint8 functionCode;

        if (channel >= 1 && channel <= 6) {
            functionCode = AppConstants::SensorRegisters::ClearChannelStartCode + (channel - 1);
        } else {
            functionCode = AppConstants::SensorRegisters::ClearAllChannelsCode;
        }

        QVector<quint16> values = { 0, functionCode };
        writeMultipleRegisters(address, values);
    } catch (...) {
        resumeReading();
        throw;
    }

    resumeReading();
}

void ModbusService::writeSingleRegister(quint16 registerAddress, quint16 value)
{
    if (m_isDisconnecting || m_isReadingPaused) {
        throw std::runtime_error("未连接到设备或读取被暂停");
    }

    QMutexLocker locker(&m_mutex);

    if (!m_serialPort || !m_serialPort->isOpen()) {
        throw std::runtime_error("未连接到设备");
    }

    QByteArray request = buildWriteSingleRegisterRequest(m_slaveAddress, registerAddress, value);
    sendRequest(request, 8);
}

QByteArray ModbusService::buildWriteSingleRegisterRequest(quint8 slaveAddress, quint16 address, quint16 value)
{
    QByteArray request(8, 0);
    request[0] = slaveAddress;
    request[1] = 0x06; // 写单个寄存器
    request[2] = (address >> 8) & 0xFF;
    request[3] = address & 0xFF;
    request[4] = (value >> 8) & 0xFF;
    request[5] = value & 0xFF;

    quint16 crc = calculateCrc16(request, 0, 6);
    request[6] = crc & 0xFF;
    request[7] = (crc >> 8) & 0xFF;

    return request;
}

void ModbusService::writeMultipleRegisters(quint16 startAddress, const QVector<quint16> &values)
{
    if (m_isDisconnecting || m_isReadingPaused) {
        throw std::runtime_error("未连接到设备或读取被暂停");
    }

    QMutexLocker locker(&m_mutex);

    if (!m_serialPort || !m_serialPort->isOpen()) {
        throw std::runtime_error("未连接到设备");
    }

    QByteArray request = buildWriteMultipleRegistersRequest(m_slaveAddress, startAddress, values);
    sendRequest(request, 8);
}

QByteArray ModbusService::buildWriteMultipleRegistersRequest(quint8 slaveAddress, quint16 startAddress, const QVector<quint16> &values)
{
    quint16 count = static_cast<quint16>(values.size());
    quint8 byteCount = static_cast<quint8>(count * 2);

    QByteArray request;
    request.resize(7 + byteCount + 2);

    request[0] = slaveAddress;
    request[1] = 0x10; // 写多个寄存器
    request[2] = (startAddress >> 8) & 0xFF;
    request[3] = startAddress & 0xFF;
    request[4] = (count >> 8) & 0xFF;
    request[5] = count & 0xFF;
    request[6] = byteCount;

    for (int i = 0; i < count; ++i) {
        request[7 + i * 2] = (values[i] >> 8) & 0xFF;
        request[8 + i * 2] = values[i] & 0xFF;
    }

    quint16 crc = calculateCrc16(request, 0, 7 + byteCount);
    request[7 + byteCount] = crc & 0xFF;
    request[8 + byteCount] = (crc >> 8) & 0xFF;

    return request;
}

int ModbusService::readConfigParameter(quint16 address)
{
    if (m_isDisconnecting) {
        throw std::runtime_error("未连接到设备");
    }

    QMutexLocker locker(&m_mutex);

    if (!m_serialPort || !m_serialPort->isOpen()) {
        throw std::runtime_error("未连接到设备");
    }

    QByteArray request = buildReadRequest(m_slaveAddress, address, 2);
    int expectedLength = 9;

    QByteArray response = sendRequest(request, expectedLength);

    if (response.size() < expectedLength) {
        throw std::runtime_error("响应数据不完整");
    }

    if (static_cast<quint8>(response[0]) != m_slaveAddress) {
        throw std::runtime_error("从机地址不匹配");
    }

    if (static_cast<quint8>(response[1]) != 0x03) {
        throw std::runtime_error("功能码错误");
    }

    // 解析两个寄存器为32位整数（高字在前）
    int value = (static_cast<quint8>(response[3]) << 24) |
                (static_cast<quint8>(response[4]) << 16) |
                (static_cast<quint8>(response[5]) << 8) |
                static_cast<quint8>(response[6]);

    return value;
}

void ModbusService::writeConfigParameter(quint16 address, int value)
{
    if (m_isDisconnecting || m_isReadingPaused) {
        throw std::runtime_error("未连接到设备或读取被暂停");
    }

    QMutexLocker locker(&m_mutex);

    if (!m_serialPort || !m_serialPort->isOpen()) {
        throw std::runtime_error("未连接到设备");
    }

    QByteArray request = buildWriteTwoRegistersRequest(m_slaveAddress, address, value);
    sendRequest(request, 8);
}

QByteArray ModbusService::buildWriteTwoRegistersRequest(quint8 slaveAddress, quint16 startAddress, int value)
{
    QByteArray request(13, 0);
    request[0] = slaveAddress;
    request[1] = 0x10; // 写多个寄存器
    request[2] = (startAddress >> 8) & 0xFF;
    request[3] = startAddress & 0xFF;
    request[4] = 0x00; // 寄存器数量高字节
    request[5] = 0x02; // 寄存器数量低字节（2个）
    request[6] = 0x04; // 字节数（4字节）

    // 32位整数分解为2个16位寄存器（高字在前）
    request[7] = (value >> 24) & 0xFF;
    request[8] = (value >> 16) & 0xFF;
    request[9] = (value >> 8) & 0xFF;
    request[10] = value & 0xFF;

    quint16 crc = calculateCrc16(request, 0, 11);
    request[11] = crc & 0xFF;
    request[12] = (crc >> 8) & 0xFF;

    return request;
}

QVector<QVector<int>> ModbusService::readDecouplingMatrix()
{
    if (m_isDisconnecting || m_isReadingPaused) {
        throw std::runtime_error("未连接到设备或读取被暂停");
    }

    QVector<QVector<int>> matrix(6, QVector<int>(6));

    QMutexLocker locker(&m_mutex);

    if (!m_serialPort || !m_serialPort->isOpen()) {
        throw std::runtime_error("未连接到设备");
    }

    for (int row = 0; row < 6; ++row) {
        for (int col = 0; col < 6; ++col) {
            quint16 address = static_cast<quint16>(
                AppConstants::SensorRegisters::DecouplingStartAddress +
                row * (AppConstants::SensorRegisters::ElementsPerRow *
                       AppConstants::SensorRegisters::RegistersPerElement +
                       AppConstants::SensorRegisters::SkipRegistersPerRow) +
                col * AppConstants::SensorRegisters::RegistersPerElement
            );

            int value = readConfigParameter(address);
            matrix[row][col] = value;

            QThread::msleep(5);
        }
    }

    return matrix;
}

void ModbusService::writeDecouplingMatrix(const QVector<QVector<int>> &matrix)
{
    if (matrix.size() != 6) {
        throw std::invalid_argument("矩阵必须是6x6");
    }

    for (const auto &row : matrix) {
        if (row.size() != 6) {
            throw std::invalid_argument("矩阵必须是6x6");
        }
    }

    if (m_isDisconnecting || m_isReadingPaused) {
        throw std::runtime_error("未连接到设备或读取被暂停");
    }

    pauseReading();
    QThread::msleep(AppConstants::Modbus::ClearChannelWaitTimeMs);

    try {
        QMutexLocker locker(&m_mutex);

        if (!m_serialPort || !m_serialPort->isOpen()) {
            throw std::runtime_error("未连接到设备");
        }

        for (int row = 0; row < 6; ++row) {
            for (int col = 0; col < 6; ++col) {
                quint16 address = static_cast<quint16>(
                    AppConstants::SensorRegisters::DecouplingStartAddress +
                    row * (AppConstants::SensorRegisters::ElementsPerRow *
                           AppConstants::SensorRegisters::RegistersPerElement +
                           AppConstants::SensorRegisters::SkipRegistersPerRow) +
                    col * AppConstants::SensorRegisters::RegistersPerElement
                );

                writeConfigParameter(address, matrix[row][col]);
                QThread::msleep(10);
            }
        }

        saveParametersToDevice();
    } catch (...) {
        resumeReading();
        throw;
    }

    resumeReading();
}

void ModbusService::saveParametersToDevice()
{
    quint16 address = AppConstants::SensorRegisters::SaveParametersAddress;
    quint8 functionCode = AppConstants::SensorRegisters::SaveParametersCode;

    QVector<quint16> values = { 0, functionCode };
    writeMultipleRegisters(address, values);

    QThread::msleep(100);
}

void ModbusService::saveConfigParameters()
{
    pauseReading();
    QThread::msleep(50);

    try {
        saveParametersToDevice();
    } catch (...) {
        resumeReading();
        throw;
    }

    resumeReading();
}

QVector<bool> ModbusService::readCoils(quint16 startAddress, quint16 numberOfPoints)
{
    // 实现类似 readHoldingRegisters
    // 使用功能码 0x01
    return QVector<bool>();
}

void ModbusService::writeSingleCoil(quint16 coilAddress, bool value)
{
    // 实现类似 writeSingleRegister
    // 使用功能码 0x05
}
```

---

## 5. 常量定义 (Constants)

### 5.1 AppConstants → AppConstants

**C++/Qt 实现**:

```cpp
// include/constants/AppConstants.h
#ifndef APPCONSTANTS_H
#define APPCONSTANTS_H

namespace AppConstants {

// Modbus 通信相关常量
namespace Modbus {
    constexpr quint8 DefaultSlaveAddress = 1;
    constexpr int DefaultReadTimeoutMs = 500;
    constexpr int DefaultWriteTimeoutMs = 500;
    constexpr int DefaultReadDelayMs = 5;
    constexpr int ClearChannelWaitTimeMs = 50;
    constexpr int ResponseTimeoutCount = 100;
    constexpr int ThreadSleepMs = 1;
}

// 数据采集相关常量
namespace DataAcquisition {
    constexpr int DefaultRefreshIntervalMs = 100;
    constexpr int MinRefreshIntervalMs = 10;
    constexpr int MaxRefreshIntervalMs = 10000;
    constexpr double DefaultTimeWindowSeconds = 5.0;
    constexpr int ReentrancePreventionDelayMs = 10;
    constexpr int ErrorRetryWaitTimeMs = 100;
}

// 传感器寄存器地址相关常量
namespace SensorRegisters {
    constexpr quint16 ForceDecimalAddress = 1568;
    constexpr quint16 TorqueDecimalAddress = 1570;
    constexpr quint16 ForceDataStartAddress = 2560;
    constexpr quint16 ForceDataRegisterCount = 12;
    constexpr quint16 MvVDataStartAddress = 2760;
    constexpr quint16 MvVDataRegisterCount = 12;
    constexpr quint16 DecimalConfigRegisterCount = 4;
    constexpr int ChannelCount = 6;
    constexpr quint16 ClearFunctionAddress = 1574;
    constexpr quint8 ClearChannelStartCode = 21;
    constexpr quint8 ClearAllChannelsCode = 27;
    constexpr quint16 DecouplingStartAddress = 1616;
    constexpr int DecouplingRowCount = 6;
    constexpr int ElementsPerRow = 6;
    constexpr int RegistersPerElement = 2;
    constexpr int SkipRegistersPerRow = 8;
    constexpr quint16 SaveParametersAddress = 1574;
    constexpr quint8 SaveParametersCode = 20;
}

// 配置参数地址常量
namespace ConfigRegisters {
    constexpr quint16 PowerOnClearSwitch = 1536;
    constexpr quint16 PowerOnClearRange = 1538;
    constexpr quint16 ZeroTrackingSwitch = 1540;
    constexpr quint16 ZeroTrackingRange = 1542;
    constexpr quint16 StabilityCondition = 1544;
    constexpr quint16 KalmanFilterLevel = 1546;
    constexpr quint16 ArithmeticFilterLevel = 1548;
    constexpr quint16 FirFilterLevel = 1550;
    constexpr quint16 FirmwareVersion = 1554;
    constexpr quint16 AcquisitionSpeed = 1562;
    constexpr quint16 ForceUnit = 1564;
    constexpr quint16 TorqueUnit = 1566;
    constexpr quint16 ForceDecimalPlaces = 1568;
    constexpr quint16 TorqueDecimalPlaces = 1570;
    constexpr quint16 TemperatureCompensationSwitch = 1572;
    constexpr quint16 Rs485Protocol = 1588;
    constexpr quint16 Rs485BaudRate = 1590;
    constexpr quint16 ModbusDataFormat = 1592;
    constexpr quint16 ModbusPacketInterval = 1594;
    constexpr quint16 ModbusSlaveAddress = 1596;
    constexpr quint16 ActiveUploadInterval = 1598;
    constexpr quint16 CorrectionK1 = 1628;
    constexpr quint16 CorrectionK2 = 1648;
    constexpr quint16 CorrectionK3 = 1668;
    constexpr quint16 CorrectionK4 = 1688;
    constexpr quint16 CorrectionK5 = 1708;
    constexpr quint16 CorrectionK6 = 1728;
}

// 默认配置值
namespace DefaultConfig {
    constexpr int ForceDecimalPlaces = 2;
    constexpr int TorqueDecimalPlaces = 3;
    constexpr int ForceChannelCount = 3;
    constexpr int TorqueChannelCount = 3;
}

} // namespace AppConstants

#endif // APPCONSTANTS_H
```

---

## 6. UI 样式实现

### 6.1 配色方案定义

**C++/Qt 实现**:

```cpp
// include/utils/ThemeColors.h
#ifndef THEMECOLORS_H
#define THEMECOLORS_H

#include <QColor>

namespace ThemeColors {

// 主色调
constexpr QRgb PrimaryColor = 0xFF00D9FF;
constexpr QRgb SecondaryColor = 0xFF0A84FF;
constexpr QRgb AccentColor = 0xFF00FFB3;

// 背景色
constexpr QRgb DarkBackgroundColor = 0xFF0D1117;
constexpr QRgb CardBackgroundColor = 0xFF161B22;

// 边框和文本
constexpr QRgb BorderColor = 0xFF30363D;
constexpr QRgb TextPrimaryColor = 0xFFE6EDF3;
constexpr QRgb TextSecondaryColor = 0xFF8B949E;

// 状态颜色
constexpr QRgb StatusDisconnected = 0xFF8B949E;
constexpr QRgb StatusConnecting = 0xFFFFD700;
constexpr QRgb StatusConnected = 0xFF00FF00;
constexpr QRgb StatusError = 0xFFFF0000;

// 辅助函数
inline QColor primary() { return QColor(PrimaryColor); }
inline QColor secondary() { return QColor(SecondaryColor); }
inline QColor accent() { return QColor(AccentColor); }
inline QColor darkBackground() { return QColor(DarkBackgroundColor); }
inline QColor cardBackground() { return QColor(CardBackgroundColor); }
inline QColor border() { return QColor(BorderColor); }
inline QColor textPrimary() { return QColor(TextPrimaryColor); }
inline QColor textSecondary() { return QColor(TextSecondaryColor); }

} // namespace ThemeColors

#endif // THEMECOLORS_H
```

### 6.2 样式表 (QSS)

**C++/Qt 实现**:

```css
/* resources/styles/dark_theme.qss */

/* 全局样式 */
QWidget {
    background-color: #0D1117;
    color: #E6EDF3;
    font-family: "Segoe UI", "Microsoft YaHei", sans-serif;
    font-size: 14px;
}

/* 主窗口 */
QMainWindow {
    background-color: #0D1117;
}

/* 卡片容器 */
QFrame#card {
    background-color: #161B22;
    border: 1px solid #30363D;
    border-radius: 8px;
}

/* 按钮 */
QPushButton {
    background-color: transparent;
    color: #E6EDF3;
    border: 2px solid #00D9FF;
    border-radius: 5px;
    padding: 8px 12px;
    font-weight: 600;
}

QPushButton:hover {
    background-color: #00D9FF;
    color: #0D1117;
}

QPushButton:pressed {
    background-color: #0A84FF;
}

QPushButton:disabled {
    opacity: 0.5;
}

/* 连接按钮 */
QPushButton#connectButton {
    background-color: qlineargradient(x1:0, y1:0, x2:1, y2:0,
                                      stop:0 #2200FFB3, stop:1 #2200D9FF);
    border-color: #00FFB3;
    color: #00FFB3;
}

QPushButton#connectButton:hover {
    background-color: qlineargradient(x1:0, y1:0, x2:1, y2:0,
                                      stop:0 #00FFB3, stop:1 #00D9FF);
    color: #0D1117;
}

/* 断开连接按钮 */
QPushButton#disconnectButton {
    background-color: qlineargradient(x1:0, y1:0, x2:1, y2:0,
                                      stop:0 #22FF6B6B, stop:1 #22FF4444);
    border-color: #FF6B6B;
    color: #FF6B6B;
}

QPushButton#disconnectButton:hover {
    background-color: qlineargradient(x1:0, y1:0, x2:1, y2:0,
                                      stop:0 #FF6B6B, stop:1 #FF4444);
    color: #FFFFFF;
}

/* 下拉框 */
QComboBox {
    background-color: #161B22;
    color: #E6EDF3;
    border: 1px solid #30363D;
    border-radius: 4px;
    padding: 8px 10px;
}

QComboBox:hover {
    border-color: #00D9FF;
}

QComboBox::drop-down {
    border: none;
    width: 20px;
}

QComboBox::down-arrow {
    image: url(:/icons/arrow_down.svg);
    width: 12px;
    height: 12px;
}

QComboBox QAbstractItemView {
    background-color: #161B22;
    border: 1px solid #00D9FF;
    border-radius: 4px;
    selection-background-color: #00D9FF;
    selection-color: #0D1117;
}

/* 文本框 */
QLineEdit {
    background-color: #161B22;
    color: #E6EDF3;
    border: 1px solid #30363D;
    border-radius: 4px;
    padding: 8px 10px;
}

QLineEdit:hover {
    border-color: #00D9FF;
}

QLineEdit:focus {
    border-color: #00D9FF;
}

/* 标签 */
QLabel {
    color: #8B949E;
}

QLabel#title {
    color: #E6EDF3;
    font-size: 20px;
    font-weight: bold;
}

QLabel#subtitle {
    color: #E6EDF3;
    font-size: 16px;
    font-weight: 600;
}

/* 表格 */
QTableWidget {
    background-color: #161B22;
    border: 1px solid #30363D;
    border-radius: 5px;
    gridline-color: #30363D;
}

QTableWidget::item {
    padding: 5px;
}

QHeaderView::section {
    background-color: #0D1117;
    color: #E6EDF3;
    padding: 8px;
    border: none;
    border-bottom: 1px solid #30363D;
    font-weight: bold;
}

/* 滚动条 */
QScrollBar:vertical {
    background-color: #161B22;
    width: 10px;
    border-radius: 5px;
}

QScrollBar::handle:vertical {
    background-color: #30363D;
    border-radius: 4px;
    min-height: 20px;
}

QScrollBar::handle:vertical:hover {
    background-color: #8B949E;
}

QScrollBar::add-line:vertical,
QScrollBar::sub-line:vertical {
    height: 0px;
}

QScrollBar:horizontal {
    background-color: #161B22;
    height: 10px;
    border-radius: 5px;
}

QScrollBar::handle:horizontal {
    background-color: #30363D;
    border-radius: 4px;
    min-width: 20px;
}

QScrollBar::handle:horizontal:hover {
    background-color: #8B949E;
}

QScrollBar::add-line:horizontal,
QScrollBar::sub-line:horizontal {
    width: 0px;
}

/* 标签页 */
QTabWidget::pane {
    border: none;
    background-color: transparent;
}

QTabBar::tab {
    background-color: #161B22;
    color: #8B949E;
    border: none;
    border-bottom: 2px solid transparent;
    padding: 10px 20px;
    margin-right: 5px;
    border-top-left-radius: 5px;
    border-top-right-radius: 5px;
    font-weight: 600;
}

QTabBar::tab:selected {
    background-color: #0D1117;
    color: #E6EDF3;
    border-bottom-color: #00FFB3;
}

QTabBar::tab:hover:!selected {
    background-color: #0D1117;
    color: #E6EDF3;
}

/* 状态指示器 */
QLabel#statusIndicator {
    border-radius: 6px;
}

QLabel#statusIndicator[status="disconnected"] {
    background-color: #8B949E;
}

QLabel#statusIndicator[status="connecting"] {
    background-color: #FFD700;
}

QLabel#statusIndicator[status="connected"] {
    background-color: #00FF00;
}

QLabel#statusIndicator[status="error"] {
    background-color: #FF0000;
}
```

### 6.3 应用样式

```cpp
// 在主窗口中应用样式
#include "utils/ThemeColors.h"
#include <QFile>

void MainWindow::applyTheme()
{
    QFile styleFile(":/styles/dark_theme.qss");
    if (styleFile.open(QIODevice::ReadOnly)) {
        QString style = styleFile.readAll();
        qApp->setStyleSheet(style);
        styleFile.close();
    }
}
```

---

## 7. 图表控件实现

### 7.1 使用 QCustomPlot

**C++/Qt 实现**:

```cpp
// include/controls/RealTimeChart.h
#ifndef REALTIMECHART_H
#define REALTIMECHART_H

#include <QCustomPlot>
#include <QVector>
#include <QString>

class RealTimeChart : public QCustomPlot
{
    Q_OBJECT

public:
    explicit RealTimeChart(QWidget *parent = nullptr);

    void setTitle(const QString &title);
    void setXLabel(const QString &label);
    void setYLabel(const QString &label);

    void addSeries(const QString &name, const QColor &color, double lineWidth = 2.0);
    void updateData(const QVector<double> &xData, const QVector<QVector<double>> &yDataArrays);
    void clear();

private:
    void setupChart();
    void updateAxes();

    QString m_title;
    QString m_xLabel;
    QString m_yLabel;
    QMap<QString, int> m_seriesIndexMap;
};

#endif // REALTIMECHART_H
```

```cpp
// src/controls/RealTimeChart.cpp
#include "RealTimeChart.h"
#include "utils/ThemeColors.h"

RealTimeChart::RealTimeChart(QWidget *parent)
    : QCustomPlot(parent)
{
    setupChart();
}

void RealTimeChart::setupChart()
{
    // 设置背景色
    setBackground(QColor(ThemeColors::CardBackgroundColor));

    // 设置网格
    xAxis->grid()->setVisible(true);
    xAxis->grid()->setPen(QPen(QColor(ThemeColors::BorderColor), 1));
    yAxis->grid()->setVisible(true);
    yAxis->grid()->setPen(QPen(QColor(ThemeColors::BorderColor), 1));

    // 设置坐标轴颜色
    xAxis->setBasePen(QPen(QColor(ThemeColors::TextSecondaryColor)));
    xAxis->setTickPen(QPen(QColor(ThemeColors::TextSecondaryColor)));
    xAxis->setSubTickPen(QPen(QColor(ThemeColors::TextSecondaryColor)));
    xAxis->setTickLabelColor(QColor(ThemeColors::TextPrimaryColor));
    xAxis->setLabelColor(QColor(ThemeColors::TextPrimaryColor));

    yAxis->setBasePen(QPen(QColor(ThemeColors::TextSecondaryColor)));
    yAxis->setTickPen(QPen(QColor(ThemeColors::TextSecondaryColor)));
    yAxis->setSubTickPen(QPen(QColor(ThemeColors::TextSecondaryColor)));
    yAxis->setTickLabelColor(QColor(ThemeColors::TextPrimaryColor));
    yAxis->setLabelColor(QColor(ThemeColors::TextPrimaryColor));

    // 设置边距
    axisRect()->setMargins(QMargins(10, 10, 10, 30));

    // 设置图例
    legend->setVisible(true);
    legend->setBrush(QBrush(QColor(0x33, 0x16, 0x1B, 0x22)));
    legend->setTextColor(QColor(ThemeColors::TextPrimaryColor));
    legend->setBorderPen(QPen(QColor(ThemeColors::BorderColor)));
    legend->setSelectedFont(font());
    legend->setSelectableParts(QCPLegend::spItems);
}

void RealTimeChart::setTitle(const QString &title)
{
    m_title = title;
    // 可以在图表上方添加标题标签
}

void RealTimeChart::setXLabel(const QString &label)
{
    m_xLabel = label;
    xAxis->setLabel(label);
}

void RealTimeChart::setYLabel(const QString &label)
{
    m_yLabel = label;
    yAxis->setLabel(label);
}

void RealTimeChart::addSeries(const QString &name, const QColor &color, double lineWidth)
{
    QCPCurve *curve = new QCPCurve(xAxis, yAxis);
    curve->setName(name);
    curve->setPen(QPen(color, lineWidth));

    int index = graphCount();
    addGraph();
    graph(index)->setPen(QPen(color, lineWidth));
    graph(index)->setName(name);

    m_seriesIndexMap[name] = index;
}

void RealTimeChart::updateData(const QVector<double> &xData, const QVector<QVector<double>> &yDataArrays)
{
    if (xData.isEmpty() || yDataArrays.isEmpty()) {
        return;
    }

    QMap<QString, int>::iterator it = m_seriesIndexMap.begin();
    for (int i = 0; i < std::min(yDataArrays.size(), m_seriesIndexMap.size()) && it != m_seriesIndexMap.end(); ++i, ++it) {
        int index = it.value();
        const QVector<double> &yData = yDataArrays[i];

        if (!yData.isEmpty()) {
            graph(index)->setData(xData, yData);
        }
    }

    rescaleAxes();
    replot();
}

void RealTimeChart::clear()
{
    for (int i = 0; i < graphCount(); ++i) {
        graph(i)->data()->clear();
    }
    replot();
}
```

---

## 8. 主窗口实现

### 8.1 MainWindow → MainWindow

**C++/Qt 实现**:

```cpp
// include/views/MainWindow.h
#ifndef MAINWINDOW_H
#define MAINWINDOW_H

#include <QMainWindow>
#include <QTimer>
#include <QMutex>
#include "viewmodels/ConnectionViewModel.h"
#include "viewmodels/ChartViewModel.h"
#include "viewmodels/DataDisplayViewModel.h"
#include "viewmodels/ConfigViewModel.h"
#include "services/ModbusService.h"

namespace Ui {
class MainWindow;
}

class MainWindow : public QMainWindow
{
    Q_OBJECT

public:
    explicit MainWindow(QWidget *parent = nullptr);
    ~MainWindow() override;

private slots:
    void onDataRefreshTimer();
    void onConnectionStatusChanged(ConnectionStatus status);
    void minimizeButtonClicked();
    void maximizeButtonClicked();
    void closeButtonClicked();

private:
    Ui::MainWindow *ui;
    ModbusService *m_modbusService;

    // ViewModel
    ConnectionViewModel *m_connectionViewModel;
    ChartViewModel *m_chartViewModel;
    DataDisplayViewModel *m_dataDisplayViewModel;
    ConfigViewModel *m_configViewModel;

    // 数据刷新
    QTimer *m_refreshTimer;
    QMutex m_dataBufferMutex;
    QVector<double> m_bufferedValues;
    QVector<double> m_bufferedMvvValues;
    bool m_hasNewData = false;

    // 小数点配置
    int m_cachedForceDecimalPlaces = 2;
    int m_cachedTorqueDecimalPlaces = 3;

    void setupConnections();
    void startDataRefreshTimer();
    void stopDataRefreshTimer();
    void refreshSensorData();
    void loadDecimalConfig();
};

#endif // MAINWINDOW_H
```

```cpp
// src/views/MainWindow.cpp
#include "MainWindow.h"
#include "ui_MainWindow.h"
#include "constants/AppConstants.h"
#include "utils/ThemeColors.h"
#include <QMessageBox>

MainWindow::MainWindow(QWidget *parent)
    : QMainWindow(parent)
    , ui(new Ui::MainWindow)
{
    ui->setupUi(this);

    // 创建 Modbus 服务
    m_modbusService = new ModbusService(this);

    // 创建 ViewModel
    m_connectionViewModel = new ConnectionViewModel(m_modbusService, this);
    m_chartViewModel = new ChartViewModel(this);
    m_configViewModel = new ConfigViewModel(m_modbusService, this);
    m_dataDisplayViewModel = new DataDisplayViewModel(m_modbusService, m_configViewModel, this);

    // 设置 UI 数据上下文
    // 在 Qt 中使用信号槽连接替代数据绑定

    // 应用主题
    QFile styleFile(":/styles/dark_theme.qss");
    if (styleFile.open(QIODevice::ReadOnly)) {
        qApp->setStyleSheet(styleFile.readAll());
        styleFile.close();
    }

    // 设置窗口属性
    setWindowFlags(Qt::FramelessWindowHint);
    setAttribute(Qt::WA_TranslucentBackground);

    // 创建刷新定时器
    m_refreshTimer = new QTimer(this);
    m_refreshTimer->setInterval(50); // 50ms
    connect(m_refreshTimer, &QTimer::timeout, this, &MainWindow::onDataRefreshTimer);

    // 连接信号槽
    setupConnections();
}

MainWindow::~MainWindow()
{
    stopDataRefreshTimer();
    delete ui;
}

void MainWindow::setupConnections()
{
    // 连接状态变更
    connect(m_connectionViewModel, &ConnectionViewModel::connectionStatusChanged,
            this, &MainWindow::onConnectionStatusChanged);

    // 连接按钮
    connect(ui->connectButton, &QPushButton::clicked,
            m_connectionViewModel, &ConnectionViewModel::connect);
    connect(ui->disconnectButton, &QPushButton::clicked,
            m_connectionViewModel, &ConnectionViewModel::disconnect);

    // 清零按钮
    connect(ui->clearButton, &QPushButton::clicked,
            m_dataDisplayViewModel, &DataDisplayViewModel::showClearDialog);

    // 配置读取按钮
    connect(ui->readConfigButton, &QPushButton::clicked,
            m_configViewModel, &ConfigViewModel::readAllConfig);

    // 配置保存按钮
    connect(ui->saveConfigButton, &QPushButton::clicked,
            m_configViewModel, &ConfigViewModel::saveConfig);

    // 窗口控制按钮
    connect(ui->minimizeButton, &QPushButton::clicked,
            this, &MainWindow::minimizeButtonClicked);
    connect(ui->maximizeButton, &QPushButton::clicked,
            this, &MainWindow::maximizeButtonClicked);
    connect(ui->closeButton, &QPushButton::clicked,
            this, &MainWindow::closeButtonClicked);
}

void MainWindow::onConnectionStatusChanged(ConnectionStatus status)
{
    // 同步连接状态到子 ViewModel
    m_chartViewModel->setIsConnected(status == ConnectionStatus::Connected);
    m_dataDisplayViewModel->setIsConnected(status == ConnectionStatus::Connected);
    m_configViewModel->setIsConnected(status == ConnectionStatus::Connected);

    // 更新 UI
    QString statusText;
    QColor statusColor;

    switch (status) {
    case ConnectionStatus::Disconnected:
        statusText = "未连接";
        statusColor = QColor(ThemeColors::StatusDisconnected);
        stopDataRefreshTimer();
        break;
    case ConnectionStatus::Connecting:
        statusText = "连接中...";
        statusColor = QColor(ThemeColors::StatusConnecting);
        break;
    case ConnectionStatus::Connected:
        statusText = "已连接";
        statusColor = QColor(ThemeColors::StatusConnected);
        loadDecimalConfig();
        m_chartViewModel->resetChartData();
        startDataRefreshTimer();
        break;
    case ConnectionStatus::Error:
        statusText = "连接错误";
        statusColor = QColor(ThemeColors::StatusError);
        stopDataRefreshTimer();
        break;
    }

    ui->statusLabel->setText(statusText);
    ui->statusIndicator->setStyleSheet(
        QString("QLabel#statusIndicator { background-color: %1; }").arg(statusColor.name()));
}

void MainWindow::startDataRefreshTimer()
{
    m_refreshTimer->start();
}

void MainWindow::stopDataRefreshTimer()
{
    m_refreshTimer->stop();
}

void MainWindow::onDataRefreshTimer()
{
    try {
        refreshSensorData();
    } catch (const std::exception &e) {
        m_dataDisplayViewModel->setErrorMessage(QString("数据读取错误: ") + e.what());
    }
}

void MainWindow::refreshSensorData()
{
    if (!m_modbusService->isConnected()) {
        return;
    }

    // 读取力值数据
    QVector<quint16> forceData = m_modbusService->readHoldingRegisters(
        AppConstants::SensorRegisters::ForceDataStartAddress,
        AppConstants::SensorRegisters::ForceDataRegisterCount);

    QThread::msleep(AppConstants::Modbus::DefaultReadDelayMs);

    // 读取 mV/V 数据
    QVector<quint16> mvvData = m_modbusService->readHoldingRegisters(
        AppConstants::SensorRegisters::MvVDataStartAddress,
        AppConstants::SensorRegisters::MvVDataRegisterCount);

    // 转换数据
    double forceDivisor = std::pow(10, m_cachedForceDecimalPlaces);
    double torqueDivisor = std::pow(10, m_cachedTorqueDecimalPlaces);

    QVector<double> values(6);
    QVector<double> mvvValues(6);

    for (int i = 0; i < 6; ++i) {
        int rawValue = (forceData[i * 2] << 16) | forceData[i * 2 + 1];
        int rawMvV = (mvvData[i * 2] << 16) | mvvData[i * 2 + 1];
        double divisor = (i < 3) ? forceDivisor : torqueDivisor;
        values[i] = rawValue / divisor;
        mvvValues[i] = rawMvV;
    }

    // 更新数据显示
    m_dataDisplayViewModel->updateSensorChannels(values, mvvValues);

    // 更新图表数据
    m_chartViewModel->updateChartData(m_dataDisplayViewModel->sensorChannels());
}

void MainWindow::loadDecimalConfig()
{
    try {
        QVector<quint16> decimalData = m_modbusService->readHoldingRegisters(
            AppConstants::SensorRegisters::ForceDecimalAddress,
            AppConstants::SensorRegisters::DecimalConfigRegisterCount);

        m_cachedForceDecimalPlaces = decimalData[0];
        m_cachedTorqueDecimalPlaces = decimalData[2];
    } catch (const std::exception &e) {
        qWarning() << "读取小数点配置失败:" << e.what();
        m_cachedForceDecimalPlaces = AppConstants::DefaultConfig::ForceDecimalPlaces;
        m_cachedTorqueDecimalPlaces = AppConstants::DefaultConfig::TorqueDecimalPlaces;
    }
}

void MainWindow::minimizeButtonClicked()
{
    showMinimized();
}

void MainWindow::maximizeButtonClicked()
{
    if (isMaximized()) {
        showNormal();
    } else {
        showMaximized();
    }
}

void MainWindow::closeButtonClicked()
{
    close();
}
```

---

## 9. CMake 构建配置

### 9.1 主 CMakeLists.txt

```cmake
cmake_minimum_required(VERSION 3.16)
project(ForceScopeQt VERSION 1.0.0 LANGUAGES CXX)

set(CMAKE_CXX_STANDARD 17)
set(CMAKE_CXX_STANDARD_REQUIRED ON)
set(CMAKE_AUTOMOC ON)
set(CMAKE_AUTORCC ON)
set(CMAKE_AUTOUIC ON)

# Qt 配置
find_package(Qt6 REQUIRED COMPONENTS Core Widgets SerialPort PrintSupport)

# 第三方库
# QCustomPlot (需要手动下载或使用 git submodule)
set(QCUSTOMPLOT_DIR "${CMAKE_SOURCE_DIR}/third_party/qcustomplot")

# 源文件
set(SOURCES
    src/main.cpp
    src/views/MainWindow.cpp
    src/models/ConfigData.cpp
    src/models/SensorChannelData.cpp
    src/models/DecouplingMatrix.cpp
    src/services/ModbusService.cpp
    src/controls/RealTimeChart.cpp
    # ... 其他源文件
)

# 头文件
set(HEADERS
    include/views/MainWindow.h
    include/models/ConfigData.h
    include/models/SensorChannelData.h
    include/models/DecouplingMatrix.h
    include/services/ModbusService.h
    include/services/IModbusService.h
    include/controls/RealTimeChart.h
    include/constants/ConnectionStatus.h
    include/constants/AppConstants.h
    include/utils/ThemeColors.h
    # ... 其他头文件
)

# UI 文件
set(UI_FILES
    resources/ui/MainWindow.ui
    # ... 其他 UI 文件
)

# 资源文件
set(RESOURCES
    resources/resources.qrc
)

# 可执行文件
add_executable(${PROJECT_NAME}
    ${SOURCES}
    ${HEADERS}
    ${UI_FILES}
    ${RESOURCES}
    ${QCUSTOMPLOT_DIR}/qcustomplot.cpp
    ${QCUSTOMPLOT_DIR}/qcustomplot.h
)

# 包含目录
target_include_directories(${PROJECT_NAME} PRIVATE
    ${CMAKE_SOURCE_DIR}/include
    ${QCUSTOMPLOT_DIR}
)

# Qt 链接
target_link_libraries(${PROJECT_NAME} PRIVATE
    Qt6::Core
    Qt6::Widgets
    Qt6::SerialPort
    Qt6::PrintSupport
)

# Windows 特定配置
if(WIN32)
    set_target_properties(${PROJECT_NAME} PROPERTIES
        WIN32_EXECUTABLE TRUE
    )
endif()

# 安装
install(TARGETS ${PROJECT_NAME}
    RUNTIME DESTINATION bin
)
```

### 9.2 资源文件 resources.qrc

```xml
<RCC>
    <qresource prefix="/">
        <file>styles/dark_theme.qss</file>
        <file>icons/arrow_down.svg</file>
        <file>icons/minimize.svg</file>
        <file>icons/maximize.svg</file>
        <file>icons/close.svg</file>
    </qresource>
</RCC>
```

---

## 10. 开发注意事项

### 10.1 内存管理

1. **QObject 父子关系**: 使用 Qt 的父子关系自动管理内存
2. **智能指针**: 对于非 QObject 类型使用 `std::shared_ptr` 或 `std::unique_ptr`
3. **避免内存泄漏**: 确保所有 `new` 对象都有对应的 `delete` 或父对象

### 10.2 线程安全

1. **QMutex**: 保护共享数据
2. **信号槽**: 跨线程通信使用 Qt::QueuedConnection
3. **QThread**: 使用 `moveToThread()` 将对象移动到工作线程

### 10.3 异常处理

1. **异常传播**: Qt 信号槽默认不传播异常，需要在槽函数中捕获
2. **错误报告**: 使用信号 `errorOccurred(const QString &message)` 报告错误
3. **日志记录**: 使用 `qDebug()`, `qWarning()`, `qCritical()` 记录日志

### 10.4 性能优化

1. **减少 UI 更新**: 批量更新数据，减少信号发射
2. **使用缓存**: 缓存格式化字符串和计算结果
3. **避免阻塞**: 耗时操作放在工作线程
4. **数据缓冲**: 使用缓冲区减少 UI 线程阻塞

### 10.5 跨平台兼容性

1. **路径分隔符**: 使用 `QDir::separator()` 或 `QFileInfo`
2. **串口名称**: Windows 使用 "COMx"，Linux 使用 "/dev/ttyUSBx"
3. **换行符**: 使用 `QTextStream::endl` 或 `\n`

### 10.6 Modbus 通信

1. **读写冲突**: 写操作前暂停读取，写完后恢复
2. **CRC 校验**: 所有响应必须验证 CRC
3. **超时处理**: 设置合理的超时时间
4. **错误重试**: 实现自动重试机制

---

## 11. 迁移检查清单

### 11.1 Models 层

- [ ] ConfigData
- [ ] ConnectionStatus
- [ ] DecouplingMatrix
- [ ] SensorChannelData
- [ ] SerialPortConfig

### 11.2 Services 层

- [ ] IModbusService 接口
- [ ] ModbusService 实现
- [ ] CRC16 计算
- [ ] 请求帧构建
- [ ] 响应帧解析

### 11.3 ViewModels 层

- [ ] MainViewModel
- [ ] ConnectionViewModel
- [ ] DataDisplayViewModel
- [ ] ChartViewModel
- [ ] ConfigViewModel
- [ ] DecouplingMatrixViewModel

### 11.4 Views 层

- [ ] MainWindow
- [ ] ConfigView
- [ ] DecouplingMatrixWindow
- [ ] ClearChannelDialog

### 11.5 Controls 层

- [ ] RealTimeChart (QCustomPlot)
- [ ] 自定义按钮
- [ ] 自定义 ComboBox
- [ ] 自定义 TextBox

### 11.6 样式和主题

- [ ] 主题颜色定义
- [ ] QSS 样式表
- [ ] 图标资源
- [ ] 字体配置

### 11.7 常量和配置

- [ ] AppConstants
- [ ] ConnectionStatus
- [ ] ThemeColors

### 11.8 构建系统

- [ ] CMakeLists.txt
- [ ] 资源文件
- [ ] UI 文件
- [ ] 第三方库集成

---

## 12. 总结

本文档详细说明了 ForceScope 项目从 C# WPF 到 C++/Qt 的迁移方案，包括：

1. **数据模型映射**: 所有 C# 模型都有对应的 C++ 实现
2. **服务层实现**: Modbus RTU 通信的完整 C++ 实现
3. **UI 样式**: 科技感主题的 QSS 样式表
4. **图表控件**: 基于 QCustomPlot 的实时图表
5. **构建系统**: CMake 配置和资源管理

迁移完成后，C++/Qt 版本将具有与原版相同的功能和用户体验，同时享受 Qt 框架的跨平台优势。

---

## 附录 A: 依赖库

### A.1 必需库

- Qt6 (Core, Widgets, SerialPort, PrintSupport)
- CMake 3.16+

### A.2 可选库

- QCustomPlot (图表库)
- Boost (可选，用于高级功能)

### A.3 安装命令

**Windows (vcpkg)**:
```bash
vcpkg install qt6 qt6-serialport qcustomplot
```

**Linux (apt)**:
```bash
sudo apt install qt6-base-dev qt6-serialport-dev libqt6charts6-dev
```

**macOS (brew)**:
```bash
brew install qt@6 qcustomplot
```

---

## 附录 B: 常见问题

### B.1 串口权限问题 (Linux)

```bash
sudo usermod -a -G dialout $USER
```

### B.2 QCustomPlot 编译错误

确保在 CMakeLists.txt 中正确添加了 QCustomPlot 源文件。

### B.3 样式不生效

检查资源文件是否正确加载，使用 `:/styles/dark_theme.qss` 路径。

### B.4 Modbus 通信超时

检查串口参数是否正确，增加超时时间。

---

**文档版本**: 1.0.0
**最后更新**: 2025-12-31
**作者**: AI Assistant