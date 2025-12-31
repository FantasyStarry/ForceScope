using System.ComponentModel;

namespace ForceScope.Models
{
    /// <summary>
    /// 解耦系数矩阵模型
    /// </summary>
    public class DecouplingMatrix : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        private int[,] _values = new int[6, 6];

        /// <summary>
        /// 获取或设置指定位置的值
        /// </summary>
        public int this[int row, int col]
        {
            get => _values[row, col];
            set
            {
                if (_values[row, col] != value)
                {
                    _values[row, col] = value;
                    OnPropertyChanged($"Item[{row},{col}]");
                }
            }
        }

        /// <summary>
        /// 获取整个矩阵数组
        /// </summary>
        public int[,] GetMatrix() => (int[,])_values.Clone();

        /// <summary>
        /// 设置整个矩阵
        /// </summary>
        public void SetMatrix(int[,] matrix)
        {
            if (matrix.GetLength(0) != 6 || matrix.GetLength(1) != 6)
                throw new ArgumentException("矩阵必须是6x6");

            for (int i = 0; i < 6; i++)
            {
                for (int j = 0; j < 6; j++)
                {
                    this[i, j] = matrix[i, j];
                }
            }
        }

        /// <summary>
        /// 重置矩阵为默认值（单位矩阵）
        /// </summary>
        public void Reset()
        {
            for (int i = 0; i < 6; i++)
            {
                for (int j = 0; j < 6; j++)
                {
                    this[i, j] = (i == j) ? 1 : 0;
                }
            }
        }

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
